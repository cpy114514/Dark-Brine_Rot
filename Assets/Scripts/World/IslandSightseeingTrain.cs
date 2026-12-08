using System;
using System.Collections.Generic;
using Mavis;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class IslandSightseeingTrain : MonoBehaviour
{
    [Min(15)] public float stationWait = 45;
    [Min(1)] public float cruiseSpeed = 9;
    [Min(.1f)] public float acceleration = 1.2f;
    [Min(5)] public float boardingRadius = 22;

    public bool AtStation => waiting > 0;
    public bool Riding => riding;
    public float SecondsToStation => AtStation ? 0 : RemainingTravelTime();
    public float RouteLength => length;

    readonly List<Vector3> route = new List<Vector3>();
    readonly List<Transform> cars = new List<Transform>();
    readonly List<float> carOffsets = new List<float>();
    float[] cumulative;
    float length, distance, waiting, speed, departureBell, nextSignSearch;
    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    Transform passengerCar;
    Vector3 station, returnPosition;
    Quaternion returnRotation;
    bool riding, previousMovementLock, previousBodyEnabled, firstDepartureReady;
    Canvas canvas;
    Text timetable;
    GameObject card;
    TMPro.TMP_Text stationSign;
    Camera tourCamera;
    Vector3 islandCenter;
    float viewYaw, viewPitch, previousFov;
    SahurWeaponLoadout weapons;
    SahurSwimmingWeapon stick;

    void Start()
    {
        station = transform.position;
        BuildRoute();
        if (route.Count < 4) { enabled = false; return; }
        CollectCars();
        waiting = stationWait;
        BuildUi();
        PlaceTrain();
    }

    void BuildRoute()
    {
        var points = new List<Vector3>();
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var track in root.GetComponentsInChildren<Transform>(true))
        {
            if (!track.name.StartsWith("KayKit - Tracks ", StringComparison.Ordinal) ||
                track.name.Contains("Station")) continue;
            Vector3 p = track.position;
            if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z)) continue;
            if (Vector3.Distance(p, station) > 1300) continue;
            // KayKit's curve pivot is the circle centre, not a point on the rails.
            if (track.name.StartsWith("KayKit - Tracks Curve", StringComparison.Ordinal))
            {
                var model = track.GetComponentInChildren<MeshFilter>();
                if (model && model.sharedMesh)
                {
                    var center = model.sharedMesh.bounds.center;
                    float sideX = Mathf.Sign(center.x), sideZ = Mathf.Sign(center.z);
                    for (int i = 0; i <= 16; i++)
                    {
                        float angle = i * Mathf.PI / 32f;
                        AddRoutePoint(points, model.transform.TransformPoint(
                            new Vector3(sideX * 2f * Mathf.Cos(angle), 0, sideZ * 2f * Mathf.Sin(angle))));
                    }
                    continue;
                }
            }
            AddRoutePoint(points, p);
        }
        if (points.Count < 4) return;
        points.Sort((a,b) => a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z));
        int first = 0;
        for (int i=1; i<points.Count; i++)
            if ((points[i]-station).sqrMagnitude < (points[first]-station).sqrMagnitude) first=i;
        route.Add(points[first]); points.RemoveAt(first);
        while (points.Count > 0)
        {
            int next=0;
            for (int i=1;i<points.Count;i++)
                if ((points[i]-route[^1]).sqrMagnitude < (points[next]-route[^1]).sqrMagnitude) next=i;
            route.Add(points[next]); points.RemoveAt(next);
        }
        // Hand-laid pieces are not numbered in travel order. Untangle the nearest-neighbour loop.
        for (int pass=0;pass<12;pass++)
        {
            bool changed=false;
            for (int i=1;i<route.Count-2;i++) for (int j=i+2;j<=route.Count;j++)
            {
                var a=route[i-1]; var b=route[i]; var c=route[j-1]; var d=route[j%route.Count];
                if (Vector3.Distance(a,b)+Vector3.Distance(c,d) <= Vector3.Distance(a,c)+Vector3.Distance(b,d)+.01f) continue;
                route.Reverse(i,j-i); changed=true;
            }
            if (!changed) break;
        }
        if (Vector3.Dot(route[1]-route[0], transform.forward)<0)
            route.Reverse(1,route.Count-1);
        cumulative = new float[route.Count+1];
        for (int i=0;i<route.Count;i++) cumulative[i+1]=cumulative[i]+Vector3.Distance(route[i],route[(i+1)%route.Count]);
        length=cumulative[^1];
        islandCenter=Vector3.zero;
        foreach(var point in route)islandCenter+=point;
        islandCenter/=route.Count;
        Debug.Log($"Island railway: {route.Count} track points, {length:0} m, approximately {length/cruiseSpeed:0} seconds per tour.",this);
    }

    static void AddRoutePoint(List<Vector3> points, Vector3 point)
    {
        foreach (var other in points) if ((point - other).sqrMagnitude < 9) return;
        points.Add(point);
    }

    void CollectCars()
    {
        cars.Add(transform); carOffsets.Add(0);
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
        {
            if (candidate==transform || !candidate.name.Contains("Train ") ||
                candidate.name.Contains("Locomotive") || Vector3.Distance(candidate.position,station)>65) continue;
            if (!candidate.name.StartsWith("KayKit - ") && !candidate.name.StartsWith("Kenney - ")) continue;
            cars.Add(candidate); carOffsets.Add(Vector3.Distance(candidate.position,station));
            if (candidate.name.Contains("Wagon") && !passengerCar) passengerCar=candidate;
        }
        if (!passengerCar) passengerCar=transform;
        foreach(var car in cars)if(car.name.Contains("Wagon Flat")){passengerCar=car;break;}
    }

    void BuildUi()
    {
        var root=new GameObject("Island railway timetable",typeof(RectTransform),typeof(Canvas));
        root.transform.SetParent(transform,false);
        canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=85;
        GameUITheme.Scale(canvas);
        var panel=GameUITheme.Rect(root.transform,"Railway timetable",new Vector2(1,0),new Vector2(400,150));
        panel.pivot=new Vector2(1,0); panel.anchoredPosition=new Vector2(-26,130);
        GameUITheme.Image(panel,GameUITheme.Surface);
        timetable=GameUITheme.Label(panel,"Departure time",21,new Vector2(-182,-75),new Vector2(365,132),TextAnchor.MiddleLeft);
        card=panel.gameObject;
    }

    void Update()
    {
        if (!player)
        {
            player=FindFirstObjectByType<ThirdPersonPlayerController>();
            if(player){body=player.GetComponent<CharacterController>();health=player.GetComponent<PlayerHealth>();}
        }
        if (!player || !body || length<=0) return;
        bool blocked=Time.timeScale<=0 || PauseSettingsMenu.IsOpen || GameUITheme.ModalOpen ||
            SecondIslandAwakening.BlocksInputFor(player) || player.ExternalControlLock;
        if (riding && (!health || health.currentHealth<=0 || PlayerDeathRespawn.IsOpen)) Dismount();
        if (!blocked)
        {
            if (waiting>0)
            {
                if(Vector3.Distance(player.transform.position,station)<90)firstDepartureReady=true;
                if(firstDepartureReady)waiting=Mathf.Max(0,waiting-Time.deltaTime);
                if (waiting<=5 && departureBell<=0) { departureBell=1; GameplayAudio.Play(GameplayAudio.Cue.Pickup,station,true); }
            }
            else
            {
                float braking=Mathf.Sqrt(Mathf.Max(0,2*acceleration*(length-distance)));
                speed=Mathf.MoveTowards(speed,Mathf.Min(cruiseSpeed,braking),acceleration*Time.deltaTime);
                distance=Mathf.Min(length,distance+Mathf.Max(.15f,speed)*Time.deltaTime);
                if (distance>=length-.02f)
                {
                    distance=0; speed=0; waiting=stationWait; departureBell=0;
                    if(riding)Dismount();
                }
            }
            PlaceTrain();
        }
        bool nearStation=Vector3.Distance(player.transform.position,station)<90;
        card.SetActive(!blocked && (riding || nearStation));
        if (card.activeSelf)
        {
            string time=AtStation ? $"Departs in {Mathf.CeilToInt(waiting)}s" : $"Next arrival in {FormatTime(SecondsToStation)}";
            string action=Cursor.lockState!=CursorLockMode.Locked ? "Click the game view to take control." : riding ? "Look around with the mouse.\nF  Return to the boarding point" :
                AtStation && Vector3.Distance(player.transform.position,passengerCar.position)<boardingRadius ? "F  Board the island tour" : "Wait beside the passenger carriage.";
            timetable.text=$"ISLAND RAILWAY\n{time}  ·  Tour {FormatTime(length/cruiseSpeed+cruiseSpeed/acceleration)}\n{action}";
        }
        if (!stationSign && Time.unscaledTime>=nextSignSearch)
        {
            nextSignSearch=Time.unscaledTime+2;
            foreach (var text in FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
                if(text.name=="Railway departure text") {stationSign=text;break;}
        }
        if(stationSign)stationSign.text="ISLAND RAILWAY\n"+(AtStation ? $"DEPARTS IN {Mathf.CeilToInt(waiting)}s" : "NEXT TRAIN  "+FormatTime(SecondsToStation))+"\nF  BOARD AT THE CARRIAGE";
        if (blocked || Cursor.lockState!=CursorLockMode.Locked || !GameControls.Down(GameControls.Command.Interact)) return;
        if (riding)Dismount();
        else if (AtStation && !player.ExternalMovementLock && !player.Swimming &&
            Vector3.Distance(player.transform.position,passengerCar.position)<boardingRadius) Board();
    }

    static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{total / 60:0}:{total % 60:00}";
    }
    float RemainingTravelTime()
    {
        float remaining=Mathf.Max(0,length-distance);
        return remaining/cruiseSpeed+Mathf.Max(0,(cruiseSpeed-speed)/acceleration)*.5f+cruiseSpeed/acceleration*.5f;
    }

    Vector3 Sample(float at)
    {
        at=Mathf.Repeat(at,length);
        int lo=0,hi=route.Count-1;
        while(lo<hi){int mid=(lo+hi)/2;if(cumulative[mid+1]<at)lo=mid+1;else hi=mid;}
        float span=cumulative[lo+1]-cumulative[lo];
        return Vector3.Lerp(route[lo],route[(lo+1)%route.Count],span>0?(at-cumulative[lo])/span:0);
    }

    void PlaceTrain()
    {
        for(int i=0;i<cars.Count;i++)
        {
            if(!cars[i])continue;
            float at=distance-carOffsets[i];
            var ahead=Sample(at+2);var behind=Sample(at-2);
            cars[i].SetPositionAndRotation(Sample(at)+Vector3.up*.48f,Quaternion.LookRotation(ahead-behind,Vector3.up));
        }
    }

    void Board()
    {
        returnPosition=player.transform.position;returnRotation=player.transform.rotation;
        previousMovementLock=player.ExternalMovementLock;previousBodyEnabled=body.enabled;
        player.RestoreSavedPose(player.transform.position,player.transform.rotation);
        player.ExternalMovementLock=true;body.enabled=false;riding=true;
        weapons=player.GetComponent<SahurWeaponLoadout>();weapons?.SetSkyboardStowed(true);
        stick=player.GetComponent<SahurSwimmingWeapon>();
        if(!stick)stick=player.gameObject.AddComponent<SahurSwimmingWeapon>();
        stick.SkyboardStow=!weapons||(weapons.CurrentWeapon==SahurWeaponLoadout.Weapon.Stick&&weapons.HasStick);
        tourCamera=Camera.main; if(tourCamera)previousFov=tourCamera.fieldOfView;
        viewYaw=0;viewPitch=0;
        waiting=Mathf.Max(waiting,8);
        CarryPassenger();
    }

    void LateUpdate()
    {
        if(!riding || !player || !passengerCar)return;
        CarryPassenger();
        if(!tourCamera)return;
        if(Cursor.lockState==CursorLockMode.Locked&&!GameUITheme.ModalOpen)
        {
            var delta=Mouse.current?.delta.ReadValue()??Vector2.zero;
            viewYaw+=delta.x*.12f;viewPitch=Mathf.Clamp(viewPitch-delta.y*.12f,-25,35);
        }
        var inward=Vector3.ProjectOnPlane(islandCenter-passengerCar.position,Vector3.up).normalized;
        var direction=Quaternion.Euler(viewPitch,viewYaw,0)*Quaternion.LookRotation(inward)*Vector3.forward;
        var focus=passengerCar.position+Vector3.up*5;
        var position=focus-direction*17+Vector3.up*7;
        tourCamera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus+direction*28-position));
        tourCamera.fieldOfView=65;
    }
    void CarryPassenger()
    {
        float sole=(body.center.y-body.height*.5f)*Mathf.Abs(player.transform.lossyScale.y);
        float deck=passengerCar.name.Contains("Wagon Flat")?1.2f:3.7f;
        player.transform.SetPositionAndRotation(passengerCar.position+Vector3.up*(deck-sole),Quaternion.Euler(0,passengerCar.eulerAngles.y,0));
    }
    void Dismount()
    {
        if(!riding)return;
        riding=false;
        weapons?.SetSkyboardStowed(false);if(stick)stick.SkyboardStow=false;
        if(tourCamera)tourCamera.fieldOfView=previousFov;
        if(player){player.ExternalMovementLock=previousMovementLock;player.RestoreSavedPose(returnPosition,returnRotation);}
        if(body)body.enabled=previousBodyEnabled;
    }
    void OnDisable(){Dismount();if(card)card.SetActive(false);}
    void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}

    [ContextMenu("Return train to station")]
    void ReturnToStation()
    {
        if(!Application.isPlaying || length<=0)return;
        Dismount();distance=0;speed=0;waiting=stationWait;departureBell=0;PlaceTrain();
    }
#if UNITY_EDITOR
    [ContextMenu("Preview passenger ride")]
    void PreviewPassengerRide()
    {
        if (!Application.isPlaying || !player || !body || riding || length<=0) return;
        ReturnToStation();firstDepartureReady=true;Board();waiting=5;
    }
#endif
}
