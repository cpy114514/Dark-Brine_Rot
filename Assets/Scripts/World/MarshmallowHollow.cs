using System;
using Mavis;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Mark = MarshmallowHollowArt.Mark;

[DisallowMultipleComponent]
public sealed class MarshmallowHollow : MonoBehaviour
{
    [SerializeField] Mesh marshmallowMesh, sugarstoneMesh;
    [SerializeField] Texture2D mineralNormal;
    [SerializeField] GameObject bellModel, crateModel;
    [SerializeField] GameObject guidePrefab, scoutPrefab, hopperPrefab, huskPrefab;
    [SerializeField] Transform authoredShell;
    static readonly Vector3 Origin = new Vector3(4200, 2640, -2500);
    static readonly Vector3 EntranceExit = new Vector3(0,0,2);
    static readonly Vector3 GalleryLift = new Vector3(7.2f,8,139.8f);
    static readonly Vector3[] Checkpoints =
    {
        new Vector3(0,0,9.5f), new Vector3(0,0,33), new Vector3(0,8,72),
        new Vector3(0,8,95), new Vector3(0,8,137)
    };
    static readonly string[] CheckpointNames = { "Pump House", "Crystalline Mine", "Echo Archive", "Kiln Antechamber", "Last Stone Wall" };
    static readonly Vector3[] ReturnLiftSites =
    {
        new Vector3(-7.4f,-2,36.5f), new Vector3(4.3f,8,77.5f), new Vector3(8.6f,8,96.9f)
    };
    static readonly int[] PrismAnswer = { 1, 3, 2 };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    static readonly Mark[] PrismMarks = { Mark.Wave, Mark.Kiln, Mark.Island };
    static readonly float[] PrismColumns = { -6.3f, 3.1f, 8.35f };
    static readonly string[] EchoNotes =
    {
        "The founders built a lift to escape the storm sea. They did not know it could draw people in.",
        "Someone replaced the old anchor with a receiver. The test record names the surface landing slope.",
        "The last surveyor saw a signal leave the island just before the aircraft fell."
    };
    static readonly float[] DoorPositions = { 29f, 68f, 99f, 130f };
    static readonly Mark[] ArchiveAnswer = { Mark.Plane, Mark.Falling, Mark.Slope };
    static readonly string[] Objectives =
    {
        "Press the kiln switch", "Align the anchor prisms", "Reconstruct the flight",
        "Defeat the Kiln Guardian", "Copy the stranger's mark"
    };
    static readonly string[] WallNotes =
    {
        "01   THE FIRST KILNS\nThe founders fired sugar crystals to lift their home above the storm sea.",
        "02   THE ANCHOR\nThe crystal lattice can pull a falling object toward a chosen landing point.",
        "03   THE CHANGED ROUTE\nSomeone re-cut the anchor for the slope where you woke. They stamped it with a picture of your club.",
        "04   THE STRANGER'S MARK\nThe final panel has two empty fields. The mark in the margin belongs to another place."
    };
    static readonly string[] Hints =
    {
        "PIP  ·  The old switch reads weight. Stand on it and set your wristband to normal gravity.",
        "PIP  ·  Reach the shelf in low gravity. Read the surveyor's bearings by the left wall before turning the prisms.",
        "PIP  ·  Find the three scene carvings, then touch the tiles in the order the journey happened.",
        "PIP  ·  Jump the floor wave and sidestep the copper vent circles. Press a mint plate in normal gravity to open the core.",
        "PIP  ·  The mark in the margin belongs to somewhere else. Take a rubbing before we leave."
    };

    public bool Bound => entrance && actor;
    public int Chapter => entrance ? entrance.Chapter : 0;
    public bool InArena => Bound && LocalFeet.z > 101f && LocalFeet.z < 130f;
    public bool Assisted => entrance && entrance.Assisted;
    public int PuzzleErrors { get; private set; }

    MarshmallowHollowEntrance entrance;
    ThirdPersonPlayerController actor;
    PlayerHealth health;
    PlayerDeathRespawn death;
    CharacterController body;
    GravityWristbandAbility gravity;
    MarshmallowHollowArt art;
    MarshmallowHollowGuardian guardian;
    Transform guide, guideVisual, hopper, shortcut, upperShortcut, reward;
    Transform resumeLift;
    ChickenBroAI hopperAI;
    CharacterController hopperBody;
    Transform[] gates = new Transform[4], prisms = new Transform[3], floorSwitches = new Transform[4];
    readonly Transform[] pressureFaces = new Transform[4];
    readonly Renderer[] pressureRenderers = new Renderer[4];
    readonly Transform[] echoes = new Transform[3];
    readonly GameObject[] echoGlows = new GameObject[3];
    readonly GameObject[] prismGlows = new GameObject[3];
    Text[] prismText = new Text[3];
    Transform[] archiveTiles = new Transform[3];
    Transform echoCache;
    readonly int[] prism = new int[3];
    readonly Mark[] archiveKeys = { Mark.Slope, Mark.Plane, Mark.Falling };
    readonly IslandRespawnPoint[] checkpoints = new IslandRespawnPoint[5];
    Text archiveStatus, rewardInscription, resumeSign;
    readonly GameObject[] captions = new GameObject[3];
    GameObject journalCard, hudCard, exitCard;
    Text hud, journal, exitPrompt;
    int sequence, checkpoint, pressedSwitch = -1;
    int renderedChapter = -1;
    float messageUntil, hopperTime = -1f;
    string message = "";
    bool journalOpen, built;
    float surfaceCameraDistance, surfaceCameraHeight;
    Vector3 LocalFeet => transform.InverseTransformPoint(body.bounds.center - Vector3.up * body.bounds.extents.y);

    public void Bind(MarshmallowHollowEntrance owner, ThirdPersonPlayerController player)
    {
        entrance = owner;
        actor = player;
        body = actor.GetComponent<CharacterController>();
        health = actor.GetComponent<PlayerHealth>();
        death = actor.GetComponent<PlayerDeathRespawn>();
        gravity = actor.GetComponent<GravityWristbandAbility>();
        surfaceCameraDistance=actor.cameraDistance;surfaceCameraHeight=actor.cameraHeight;
        actor.cameraDistance=8f;actor.cameraHeight=2.7f;
        if (!built) Build();
        health.OnDeath.AddListener(OnPlayerDeath);
        death.Respawned += OnRespawn;
        owner.PlaceAt(transform.TransformPoint(Checkpoints[0]), transform.rotation);
        death.SetCheckpoint(checkpoints[0]);
        sequence = owner.ArchiveSteps;
        archiveStatus.text = "CHRONICLE   " + sequence + " / 3";
        for (int i = 0; i < prism.Length; i++)
        {
            prism[i] = Chapter >= 2 ? PrismAnswer[i] : (owner.PrismSettings >> (i * 2)) & 3;
            RefreshPrism(i);
        }
        RefreshResumeLift();
        RefreshChapter();
    }

    public void Unbind()
    {
        if(actor){actor.cameraDistance=surfaceCameraDistance;actor.cameraHeight=surfaceCameraHeight;}
        if (health) health.OnDeath.RemoveListener(OnPlayerDeath);
        if (death) death.Respawned -= OnRespawn;
        if (hudCard) hudCard.SetActive(false);
        if (journalCard) journalCard.SetActive(false);
        if (exitCard) exitCard.SetActive(false);
        entrance = null;
        actor = null;
    }

    void Build()
    {
        built = true;
        transform.position = Origin;
        art = new MarshmallowHollowArt(marshmallowMesh,sugarstoneMesh,mineralNormal);
        BuildShell();
        BuildLobby();
        BuildMine();
        BuildArchive();
        BuildArena();
        BuildGallery();
        BuildEchoes();
        BuildServiceLifts();
        BuildUi();
        for (int i=0;i<floorSwitches.Length;i++)
        {
            pressureFaces[i]=floorSwitches[i].GetChild(1);
            pressureRenderers[i]=pressureFaces[i].GetComponentInChildren<Renderer>();
        }
        for (int i = 0; i < checkpoints.Length; i++)
        {
            var point = MarshmallowHollowArt.Node(transform, "Hollow checkpoint " + (i + 1), Checkpoints[i]);
            var checkpointMarker = point.gameObject.AddComponent<IslandRespawnPoint>();
            checkpointMarker.pointName = CheckpointNames[i];
            checkpointMarker.isDefault = checkpointMarker.useAsFallback = false;
            checkpointMarker.activationRadius = 0f; // Activated by crossing the room threshold.
            checkpoints[i] = checkpointMarker;
            art.Rounded(point, "Checkpoint inlay", new Vector3(-2.9f,.09f,0), new Vector3(1,.18f,1), art.Mint);
        }
        if (guidePrefab)
        {
            guide = Instantiate(guidePrefab, transform.TransformPoint(new Vector3(-4,0,8)), transform.rotation, transform).transform;
            guide.name = "Pip - hollow guide";
            guideVisual = guide.Find("Bouncy visual");
        }
    }

    void BuildServiceLifts()
    {
        resumeLift = BuildServiceLift("Resume lift", new Vector3(5.8f,0,7.7f));
        resumeSign = art.Panel(resumeLift, "RESUME EXPLORATION", new Vector3(0,2.1f,1.5f), 4.1f, .88f);
        for (int i = 0; i < ReturnLiftSites.Length; i++)
        {
            var lift = BuildServiceLift(CheckpointNames[i + 1] + " surface lift", ReturnLiftSites[i]);
            art.Panel(lift, "SURFACE LIFT", new Vector3(0,2.1f,1.5f), 3.3f, .62f);
        }
    }

    Transform BuildServiceLift(string name, Vector3 site)
    {
        var lift = MarshmallowHollowArt.Node(transform, name, site);
        art.Rounded(lift, "Lift floor plate", new Vector3(0,-.105f,0), new Vector3(3.18f,.24f,3.08f), art.Mint, true);
        art.Box(lift, "Lift sign support", new Vector3(0,1.03f,1.7f), new Vector3(.25f,2.1f,.28f), art.Copper);
        return lift;
    }

    void RefreshResumeLift()
    {
        int stop = entrance.DeepestCheckpoint;
        resumeLift.gameObject.SetActive(stop > 0);
        if (stop > 0) resumeSign.text = "RESUME EXPLORATION\n" + CheckpointNames[stop];
    }

    void BuildShell()
    {
        var fill = MarshmallowHollowArt.Node(transform,"Soft reflected cave light",Vector3.zero).gameObject.AddComponent<Light>();
        fill.type = LightType.Directional; fill.color = new Color(.77f,.81f,1f); fill.intensity = .29f;
        fill.transform.localRotation = Quaternion.Euler(39f,-132f,0);
        fill.shadows = LightShadows.None;
        Room("Sugarstone pump house", 0, -2, 30, 35, 14, -3, art.Stone, new Color(1f,.66f,.38f));
        Room("Crystalline mine", -2, 30, 56, 37, 22, 3, art.Shadow, new Color(.39f,.81f,1f));
        Room("Anchor overlook", 8, 56, 69, 27, 14, -1, art.Stone, new Color(.60f,1f,.83f));
        Room("Echo archive", 8, 69, 100, 36, 16, -3, art.Ink, new Color(.65f,.71f,1f));
        Room("Kiln heart", 8, 100, 130, 37, 17, 0, art.Stone, new Color(1f,.47f,.27f));
        Room("Last stone wall", 8, 130, 150, 30, 16, 0, art.Shadow, new Color(.58f,.94f,.79f));
        if (!authoredShell)
        {
            art.Box(transform, "Back wall", new Vector3(0,7.3f,-2.2f), new Vector3(25,15.5f,1.2f), art.Shadow);
            art.Box(transform, "End wall", new Vector3(0,16f,150.5f), new Vector3(25,16.5f,1.2f), art.Stone);
        }
        for (int i = 0; i < 4; i++)
        {
            float z = DoorPositions[i];
            float y = i == 0 ? 0 : 8;
            float width = i == 0 ? 7.6f : 9.5f;
            float outer = i >= 2 ? 18.3f : 13.4f;
            art.Arch(transform, new Vector3(0,y,z-.95f), width+2.2f, 8.4f, art.Stone);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Box(transform, "Bulkhead wing", new Vector3(side * (width*.5f+outer)*.5f,y+6.9f,z),
                    new Vector3(outer-width*.5f+.06f,14.2f,1.55f), art.Stone);
                art.Lantern(transform,new Vector3(side*(width*.5f+1.85f),y+3.28f,z-1.3f),
                    art.Amber,new Color(1,.58f,.34f),9);
            }
            art.Box(transform, "Sealed roof seam", new Vector3(0,y+13.9f,z), new Vector3(outer*2,8.5f,1.66f), art.Shadow);
            gates[i] = art.Box(transform, "Sealed sugarstone door " + (i+1), new Vector3(0,y+4.8f,z),
                new Vector3(width+.10f,9.6f,1.10f), art.Copper);
        }
        // The top of the mine is a shelf, with a smooth lip at the last jump.
        art.Box(transform, "High shelf face", new Vector3(0,2.5f,56.45f), new Vector3(24,10.75f,.85f), art.Stone);
    }

    void Room(string name, float y, float start, float end, float width, float height, float bias, Material rock, Color light)
    {
        var room = MarshmallowHollowArt.Node(transform, name, Vector3.zero);
        if (!authoredShell) art.Cavern(room, start, end, y, width, height, bias, rock);
        float span = end - start;
        art.Illuminate(room,new Vector3(bias*.35f,y+height*.51f,(start+end)*.5f),light,Mathf.Min(19f,span*.92f),6.5f);
        if (authoredShell) return;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = Mathf.Lerp(start+2,end-2,(i+.48f)/3);
                float x = side * (9.5f + (i==1 ? 1.1f : 0f));
                var rib = art.Stratum(room, "Fractured mineral rib", new Vector3(x*1.15f,y+height*.71f,z),
                    new Vector3(3.0f,height*.58f,span*.27f), i == 1 ? art.Sugar : rock);
                rib.localRotation = Quaternion.Euler(side*11, i*27, side*28);
                art.Crystal(rib,new Vector3(0,-height*.245f,0),1.6f+i*.58f,i==1?art.Rose:art.Mint)
                    .localRotation=Quaternion.Euler(164,32*i,18*side);
                if (i % 2 == 0 || span > 24)
                {
                    var stand = new Vector3(x*.73f,y,z+1.2f);
                    art.Stratum(room,"Mineral lantern pillar",stand+Vector3.up*1.52f,new Vector3(1.08f,3.15f,.86f),art.Copper,true);
                    art.Lantern(room,stand+Vector3.up*3.22f,light.r>.85f?art.Amber:art.Mint,light,13.5f);
                }
            }
        }
    }

    void BuildLobby()
    {
        art.Arch(transform, new Vector3(0,0,1), 7.8f, 7.2f, art.Stone);
        art.Panel(transform, "THE HOLLOW PUMP HOUSE", new Vector3(0,10.5f,11.8f), 9.8f,1.05f);
        art.Lantern(transform, new Vector3(-3.8f,3.9f,6.6f),art.Amber,new Color(1f,.66f,.35f),12);
        art.Lantern(transform, new Vector3(3.8f,3.9f,6.6f),art.Mint,new Color(.54f,.92f,.85f),12);
        MountProp(crateModel, "Abandoned pump supplies", new Vector3(9.6f,0,12f), new Vector3(3.5f,2.9f,2.4f), 16);
        var exitSign = MarshmallowHollowArt.Node(transform, "Interior exit sign", new Vector3(4.25f,3.40f,2.15f));
        exitSign.localRotation = Quaternion.Euler(0,180,0);
        art.Panel(exitSign, "SURFACE EXIT", Vector3.zero, 2.85f,.68f);
        art.Panel(transform, "I   THE FIRST KILNS", new Vector3(0,11.5f,26.1f), 12,.88f);
        var wall = CarvingWall(new Vector3(-14.3f,3.7f,18.5f), 0);
        Relief(wall,Mark.Wave, new Vector3(-5.5f,0,0), art.Mint);
        Relief(wall,Mark.Kiln, Vector3.zero, art.Amber);
        Relief(wall,Mark.Island, new Vector3(5.5f,0,0), art.Rose);
        floorSwitches[0] = FloorSwitch(new Vector3(0,0,21), art.Mint);
        if (Chapter < 1)
        {
            Spawn(scoutPrefab, "Kiln scout", new Vector3(-6,0,13), 54, 8, 12);
            Spawn(scoutPrefab, "Kiln scout", new Vector3(6,0,18), 54, 8, 12);
        }
    }

    void BuildMine()
    {
        JumpPad(new Vector3(0,0,33), new Vector3(9.4f,.80f,6.4f));
        JumpPad(new Vector3(-2.9f,1.95f,39), new Vector3(6.6f,.9f,5.6f));
        JumpPad(new Vector3(2.2f,4.1f,45), new Vector3(6.4f,.9f,5.6f));
        JumpPad(new Vector3(-2.0f,6.2f,50.7f), new Vector3(6.8f,.9f,5.5f));
        JumpPad(new Vector3(0,7.25f,55.1f), new Vector3(7.5f,.9f,4.8f));
        JumpPad(new Vector3(7.5f,-.6f,39), new Vector3(4.4f,.9f,4.6f));
        shortcut = MarshmallowHollowArt.Node(transform, "Restored mine lift", new Vector3(6.7f,0,33));
        art.Rounded(shortcut, "Lift stone", new Vector3(0,-.25f,0), new Vector3(3.4f,.52f,3.6f), art.Mint, true);
        art.Panel(shortcut, "RETURN LIFT", new Vector3(0,2f,1.7f), 3.55f,.67f);
        upperShortcut = MarshmallowHollowArt.Node(transform,"Upper return lift",new Vector3(6,8,60));
        art.Rounded(upperShortcut,"Lift disc",new Vector3(0,-.11f,0),new Vector3(3.25f,.26f,3.4f),art.Mint);
        art.Panel(transform, "II   THE ANCHOR\nBounce across the mine to the survey shelf", new Vector3(0,12.8f,34), 10.5f,1.3f);
        var bearings = MarshmallowHollowArt.Node(transform,"Surveyor's bearings",new Vector3(-8.25f,11.5f,62.4f));
        bearings.localRotation = Quaternion.Euler(0,-85,0);
        art.Panel(bearings,"SURVEYOR'S BEARINGS\nWave faces sunrise. Kiln faces sunset. Island faces the southern sea.",Vector3.zero,9.7f,1.4f);
        art.Panel(transform,"NORTH ↑   ·   EAST →   ·   SOUTH ↓   ·   WEST ←",new Vector3(0,19.5f,66.65f),10.2f,.76f);
        for (int i = 0; i < prisms.Length; i++)
        {
            Vector3 p = new Vector3(PrismColumns[i],8,63.4f);
            var pedestal = art.Rounded(transform, "Anchor prism pedestal", p + Vector3.up*.63f, new Vector3(2.2f,1.26f,2.1f), art.Stone, true);
            prisms[i] = MarshmallowHollowArt.Node(pedestal, "Rotating prism " + (i+1), Vector3.up*1.42f);
            art.Crystal(prisms[i], Vector3.zero, 1.12f, i == 1 ? art.Rose : art.Mint);
            art.Box(prisms[i], "Directional notch", new Vector3(0,0,-.82f), new Vector3(.25f,.32f,1.0f), art.Amber, false);
            art.Glyph(transform, PrismMarks[i], p + new Vector3(0,3.55f,.76f), 1.25f, art.Amber);
            prismGlows[i] = art.Crystal(transform,p+Vector3.up*4.8f,.63f,art.Mint).gameObject;
            prismGlows[i].SetActive(false);
            prismText[i] = art.Panel(transform, "PRISM   N", p + new Vector3(0,1.08f,-1.25f), 2.4f,.57f);
        }
        floorSwitches[1] = FloorSwitch(new Vector3(0,8,59.4f), art.Amber);
        var wall = CarvingWall(new Vector3(-11.75f,11.9f,63), 1, 10);
        Relief(wall,Mark.Island,Vector3.zero,art.Mint);
        if (Chapter < 2)
        {
            hopper = Spawn(hopperPrefab, "Springtail", new Vector3(7.8f,-2,35.9f), 66, 9, 13);
            if (hopper) { hopperAI = hopper.GetComponent<ChickenBroAI>(); hopperBody = hopper.GetComponent<CharacterController>(); }
            var husk = Spawn(huskPrefab, "Sugar husk", new Vector3(-7.6f,-2,46), 105, 12, 14);
            if (husk) art.Rounded(husk, "Crystallized shell", new Vector3(0,1.3f,.58f), new Vector3(1.22f,1.05f,.74f), art.Copper);
        }
    }

    void BuildArchive()
    {
        art.Panel(transform, "III   THE CHANGED ROUTE", new Vector3(0,19.5f,88.9f), 13,.86f);
        var wall = CarvingWall(new Vector3(-14.5f,12.45f,87), 2);
        Relief(wall,Mark.Slope, new Vector3(-5.5f,0,0), art.Rose);
        Relief(wall,Mark.Plane, Vector3.zero, art.Amber);
        Relief(wall,Mark.Falling, new Vector3(5.5f,0,0), art.Mint);
        ArchiveScene(new Vector3(5.4f,11.1f,74.7f), 0, Mark.Plane, "The aircraft enters the storm.", art.Amber);
        ArchiveScene(new Vector3(10.2f,11.1f,89.5f), 90, Mark.Falling, "A signal pulls someone out of the sky.", art.Mint);
        ArchiveScene(new Vector3(5.8f,11.1f,94.4f), 0, Mark.Slope, "A trail of footprints begins on the waking slope.", art.Rose);
        art.Glyph(captions[2].transform,Mark.Club,new Vector3(0,4.03f,-.39f),.7f,art.Amber);
        for (int i = 0; i < archiveTiles.Length; i++)
        {
            Vector3 p = new Vector3((i-1)*5.1f,8,83);
            archiveTiles[i] = art.Rounded(transform, archiveKeys[i]+" tile", p+Vector3.up*.72f, new Vector3(2.45f,1.44f,1.42f), art.Copper, true);
            art.Glyph(archiveTiles[i],archiveKeys[i], new Vector3(0,.16f,-.76f), .92f, art.Amber);
        }
        archiveStatus = art.Panel(transform,"CHRONICLE   0 / 3",new Vector3(0,9.4f,89.0f), 7.8f,.8f);
        if (Chapter < 3) Spawn(scoutPrefab, "Archive sentry", new Vector3(-7,8,73.5f), 65, 9, 7);
        art.Panel(transform, "KILN CHECKPOINT", new Vector3(0,18.5f,97.3f), 6.4f,.70f);
    }

    void BuildArena()
    {
        art.Rounded(transform,"Scorched kiln foundation",new Vector3(0,7.97f,117),new Vector3(14.8f,.10f,14.8f),art.Shadow);
        for(int i=0;i<12;i++)
        {
            float angle=i*Mathf.PI/6f;
            var at=new Vector3(Mathf.Sin(angle)*7.8f,8.035f,117+Mathf.Cos(angle)*7.8f);
            art.Box(transform,"Copper kiln inlay",at,new Vector3(.52f,.075f,1.17f),art.Copper,false).localRotation=Quaternion.Euler(0,i*30,0);
        }
        floorSwitches[2] = FloorSwitch(new Vector3(-9,8,113.5f), art.Amber);
        floorSwitches[3] = FloorSwitch(new Vector3(9,8,117), art.Amber);
        for (int side = -1; side <= 1; side += 2)
        {
            var pier = art.Stratum(transform,"Furnace buttress",new Vector3(side*13.65f,12.5f,118f),new Vector3(4.3f,10.8f,5.8f),art.Stone,true);
            art.Glyph(pier,Mark.Kiln,new Vector3(0,1.1f,-3.08f),1.6f,art.Amber);
            art.Lantern(transform,new Vector3(side*11.7f,12.2f,120.5f),art.Amber,new Color(1f,.40f,.17f),14);
        }
        if (Chapter >= 4) return;
        var boss = MarshmallowHollowArt.Node(transform, "The Kiln Guardian", new Vector3(0,8,117));
        boss.gameObject.tag = "Enemy";
        guardian = boss.gameObject.AddComponent<MarshmallowHollowGuardian>();
        guardian.Build(this, art);
    }

    void BuildGallery()
    {
        art.Panel(transform, "IV   THE LAST PANEL", new Vector3(0,14.8f,148.9f), 14.3f,.9f);
        art.Panel(transform, "", new Vector3(-5.8f,11.65f,148.8f), 7.9f,3.55f);
        art.Panel(transform, "", new Vector3(5.8f,11.65f,148.8f), 7.9f,3.55f);
        art.Glyph(transform, Mark.Waymark, new Vector3(0,12.05f,148.59f), 1.37f, art.Mint);
        art.Lantern(transform,new Vector3(0,15.4f,143.8f),art.Mint,new Color(.58f,1f,.83f),14.5f);
        reward = art.Rounded(transform, "Waymark rubbing and cave supplies", new Vector3(0,8.7f,144.5f),
            new Vector3(3.05f,1.4f,1.65f), art.Copper, true);
        art.Glyph(reward, Mark.Waymark, new Vector3(0,.18f,-.85f), .72f, art.Amber);
        rewardInscription = art.Panel(transform, "THE STRANGER'S MARK", new Vector3(0,10.1f,145.3f), 6.6f,.74f);
        art.Panel(transform, "SURFACE LIFT", new Vector3(7.2f,11.0f,141.65f), 4.6f,.76f);
        art.Rounded(transform,"Surface lift disc",GalleryLift + Vector3.down*.12f,new Vector3(3.5f,.24f,3.5f),art.Mint,true);
    }

    void ArchiveScene(Vector3 position, float yaw, Mark mark, string note, Material tint)
    {
        var scene = MarshmallowHollowArt.Node(transform,"Archive scene " + mark,position);
        scene.localRotation = Quaternion.Euler(0,yaw,0);
        art.Stratum(scene,"Broken archive slab",new Vector3(0,-.22f,.26f),new Vector3(4.4f,4.2f,1.3f),art.Stone,true);
        art.Glyph(scene,mark,new Vector3(0,.45f,-.46f),1.65f,tint);
        art.Panel(scene,note,new Vector3(0,-1.65f,-.58f),6.4f,.68f);
    }

    void MountProp(GameObject model, string name, Vector3 at, Vector3 size, float yaw)
    {
        if (!model) return;
        var baseNode = MarshmallowHollowArt.Node(transform,name,at);
        baseNode.localRotation = Quaternion.Euler(0,yaw,0);
        SecondIslandProp.Mount(model,baseNode,Vector3.up*(size.y*.5f),size,Quaternion.identity);
        var body = baseNode.gameObject.AddComponent<BoxCollider>();
        body.center = Vector3.up*(size.y*.5f);
        body.size = size;
    }

    void BuildEchoes()
    {
        var sites = new[] { new Vector3(-12.6f,0,8.1f), new Vector3(13.1f,-2,45.2f), new Vector3(-12.9f,8,76.4f) };
        for (int i = 0; i < sites.Length; i++)
        {
            echoes[i] = MarshmallowHollowArt.Node(transform,"Echo alcove " + (i+1),sites[i]);
            Vector3 outside = i == 1 ? Vector3.right : Vector3.left;
            art.Stratum(echoes[i],"Echo plinth",outside*.6f+Vector3.up*.43f,new Vector3(2.1f,.86f,2.3f),art.Stone,true);
            echoGlows[i] = art.Crystal(echoes[i],outside*.65f+Vector3.up*1.55f,.84f,art.Amber).gameObject;
            art.Lantern(echoes[i],Vector3.up*3.1f,art.Amber,new Color(.90f,.70f,.44f),7.8f);
            art.Panel(echoes[i],"SURVEY ECHO",outside*.65f+new Vector3(0,2.23f,-.46f),2.4f,.48f);
        }
        echoCache = MarshmallowHollowArt.Node(transform,"Surveyors' cache",new Vector3(-7.2f,8,140.9f));
        if (bellModel) SecondIslandProp.Mount(bellModel,echoCache,Vector3.up*1.15f,new Vector3(1.7f,2.3f,1.7f),Quaternion.identity);
        var hitbox = echoCache.gameObject.AddComponent<BoxCollider>(); hitbox.center = Vector3.up*.82f; hitbox.size = new Vector3(1.7f,1.65f,1.7f);
        art.Panel(echoCache,"SURVEYORS' CACHE\nThree echoes unlock the keeper's scroll",new Vector3(0,2.6f,.38f),6.7f,1.16f);
        RefreshEchoes();
    }

    void RefreshEchoes()
    {
        for (int i=0;i<echoGlows.Length;i++)
            if (echoGlows[i]) echoGlows[i].SetActive((entrance.EchoMask & (1<<i)) == 0);
    }

    Transform CarvingWall(Vector3 position, int chapter, float width=16.3f)
    {
        var wall=MarshmallowHollowArt.Node(transform,"History wall " + (chapter+1),position);
        wall.localRotation=Quaternion.Euler(0,-90,0);
        art.Box(wall,"Stone slab",new Vector3(0,-.38f,.55f),new Vector3(width,4.95f,.90f),art.Shadow,true);
        captions[chapter]=art.Panel(wall,WallNotes[chapter],new Vector3(0,-2.15f,-.1f),width-.55f,1.5f).transform.parent.parent.gameObject;
        return wall;
    }
    void Relief(Transform wall, Mark mark, Vector3 p, Material tint)
    {
        art.Rounded(wall,"Carved stone panel",p,new Vector3(4.55f,3.45f,.48f),art.Ink,true);
        art.Glyph(wall,mark,p-Vector3.forward*.29f,1.62f,tint);
    }
    void JumpPad(Vector3 top, Vector3 size)
    {
        art.Rounded(transform,"Soft marshmallow ledge",top-Vector3.up*(size.y*.5f),size,art.Sugar,true);
        art.Rounded(transform,"Bright marshmallow rim",top-Vector3.up*.06f,new Vector3(size.x*.87f,.16f,size.z*.86f),art.Mint);
    }
    Transform FloorSwitch(Vector3 p, Material tint)
    {
        var root = MarshmallowHollowArt.Node(transform,"Weight switch",p);
        art.Rounded(root,"Copper switch seat",new Vector3(0,-.13f,0),new Vector3(4.3f,.27f,3.95f),art.Copper);
        art.Rounded(root,"Soft pressure surface",new Vector3(0,-.025f,0),new Vector3(3.85f,.13f,3.55f),tint);
        return root;
    }

    Transform Spawn(GameObject prefab, string enemyName, Vector3 p, float hp, float damage, float sight)
    {
        if (!prefab) return null;
        var unit = Instantiate(prefab,transform.TransformPoint(p),transform.rotation,transform);
        unit.name = enemyName;
        var enemyHealth = unit.GetComponent<Health>();
        if (enemyHealth) enemyHealth.currentHealth = enemyHealth.maxHealth = hp;
        var ai = unit.GetComponent<ChickenBroAI>();
        if (ai)
        {
            ai.sightRange = sight; ai.giveUpRange = sight + 8; ai.strikeDamage = damage; ai.lungeDamage = damage+3;
            ai.attackCooldown = 1.7f;
        }
        var visual = unit.GetComponent<MarshmallowEnemyVisual>();
        if (visual) { visual.redEyeRadius = sight; visual.chaseStopRadius = sight+8; }
        return unit.transform;
    }

    void BuildUi()
    {
        var root = new GameObject("Hollow guidance",typeof(RectTransform),typeof(Canvas));
        root.transform.SetParent(transform,false);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 87;
        GameUITheme.Scale(canvas);
        var status = GameUITheme.Rect(root.transform,"Exploration objective",new Vector2(0,1),new Vector2(510,150));
        status.pivot=new Vector2(0,1); status.anchoredPosition=new Vector2(28,-161);
        GameUITheme.Image(status,GameUITheme.Surface);
        hud = GameUITheme.Label(status,"Pip",19,new Vector2(-237,-75),new Vector2(474,143),TextAnchor.MiddleLeft);
        hudCard = status.gameObject;
        var exit = GameUITheme.Rect(root.transform,"Hollow exit prompt",new Vector2(.5f,0),new Vector2(510,52));
        exit.anchoredPosition = new Vector2(0,107);
        GameUITheme.Image(exit,GameUITheme.Surface);
        exitPrompt = GameUITheme.Label(exit,"Return to surface",21,new Vector2(0,-26),new Vector2(485,48),TextAnchor.MiddleCenter);
        exitCard = exit.gameObject;
        exitCard.SetActive(false);
        var notes = GameUITheme.Rect(root.transform,"Wall journal",new Vector2(1,.5f),new Vector2(515,476));
        notes.pivot=new Vector2(1,.5f); notes.anchoredPosition=new Vector2(-28,0);
        GameUITheme.Image(notes,GameUITheme.Surface);
        journal=GameUITheme.Label(notes,"Recorded murals",20,new Vector2(0,-238),new Vector2(465,433),TextAnchor.UpperLeft);
        journalCard=notes.gameObject; journalCard.SetActive(false);
    }

    void Update()
    {
        if (!Bound) return;
        bool show = actor.isActiveAndEnabled && !actor.ExternalControlLock && health.currentHealth>0 && !GameUITheme.ModalOpen;
        hudCard.SetActive(show);
        journalCard.SetActive(show && journalOpen);
        if (!show)
        {
            exitCard.SetActive(false);
            return;
        }
        Vector3 feet = LocalFeet;
        bool atExit = AtSurfaceLift(feet);
        exitCard.SetActive(atExit);
        if (atExit) exitPrompt.text = GameUITheme.InteractPrompt("Return to Marshmallow Island");
        if (!entrance.CanAct())
        {
            ShowObjective("");
            return;
        }
        if (atExit && body.isGrounded && GameControls.Down(GameControls.Command.Interact))
        {
            entrance.Leave();
            return;
        }
        int step = 0;
        for (int i=1;i<Checkpoints.Length && Chapter>=i;i++)
            if (feet.z>=Checkpoints[i].z-1.4f) step=i;
        if (body.isGrounded && step > checkpoint)
        {
            checkpoint=step;
            death.SetCheckpoint(checkpoints[checkpoint]);
            if (step > entrance.DeepestCheckpoint)
            {
                entrance.RememberCheckpoint(step);
                RefreshResumeLift();
                Notify("LIFT STOP SAVED\n" + CheckpointNames[step], 2.8f);
            }
        }
        if (feet.y < -7f || Mathf.Abs(feet.x) > 25 || feet.z < -5 || feet.z > 154)
        {
            entrance.PlaceAt(checkpoints[checkpoint].GroundPosition, transform.rotation);
            return;
        }
        MoveGuide(feet);
        AnimateHopper(feet);
        RefreshChapter();
        TickSwitches(feet);
        string context = "";
        int resumeStop = entrance.DeepestCheckpoint;
        if (resumeStop > 0 && Near(feet, resumeLift.localPosition, 2.4f))
        {
            context = "RESUME AT " + CheckpointNames[resumeStop].ToUpperInvariant();
            if (GameControls.Down(GameControls.Command.Interact) &&
                entrance.TakeInteriorLift(checkpoints[resumeStop].GroundPosition, transform.rotation))
            {
                checkpoint = resumeStop;
                death.SetCheckpoint(checkpoints[checkpoint]);
                return;
            }
        }
        else if (Chapter==3 && entrance.GuardianDefeats>=3 && !Assisted && Near(feet,Checkpoints[3],5.5f))
        {
            context = "ASK PIP FOR HELP";
            if (GameControls.Down(GameControls.Command.Interact))
            {
                entrance.EnableAssistance();
                Notify("PIP  ·  I loosened the braces. The guardian will stay open longer.");
            }
        }
        else if (Chapter>=2 && Near(feet,shortcut.localPosition,3.15f))
        {
            context = "USE THE RESTORED LIFT";
            if (GameControls.Down(GameControls.Command.Interact))
                entrance.TakeInteriorLift(upperShortcut.position,transform.rotation);
        }
        else if (Chapter>=2 && Near(feet,upperShortcut.localPosition,1.85f))
        {
            context = "TAKE THE LIFT DOWN";
            if (GameControls.Down(GameControls.Command.Interact))
                entrance.TakeInteriorLift(shortcut.position,transform.rotation);
        }
        else if (Chapter==1)
        {
            if (!gravity.NormalGravity && body.isGrounded && Near(feet, Checkpoints[1], 3.7f))
            {
                context = "BOUNCE  ·  AIM TOWARD THE FIRST LEDGE";
                if (GameControls.Down(GameControls.Command.Interact) && actor.TryCandySpring(4.75f))
                    GameplayAudio.Play(GameplayAudio.Cue.Pickup, actor.transform.position, true);
            }
            else
            {
                int index = Closest(feet, prisms, 2.85f);
                if (index>=0)
                {
                    context = "TURN PRISM " + (index+1);
                    if (GameControls.Down(GameControls.Command.Interact)) RotatePrism(index);
                }
            }
        }
        else if (Chapter==2)
        {
            int index = Closest(feet, archiveTiles, 2.75f);
            if (index>=0)
            {
                context = "TOUCH " + archiveKeys[index].ToString().ToUpperInvariant() + " TILE";
                if (GameControls.Down(GameControls.Command.Interact)) SelectTile(archiveKeys[index]);
            }
        }
        else if (Chapter==4 && Near(feet,reward.localPosition,3.6f))
        {
            context = entrance.RewardClaimed ? "READ THE RUBBING" : entrance.WaymarkCopied ?
                "TAKE THE REMAINING SUPPLIES" : "TAKE THE RUBBING AND SUPPLIES";
            if (GameControls.Down(GameControls.Command.Interact))
            {
                int claimed = entrance.ClaimReward();
                Notify(claimed>0 ? "MARK COPIED TO THE JOURNAL  ·  +" + claimed + " HEALING " + (claimed==1 ? "PACK" : "PACKS") :
                    entrance.RewardClaimed ? WallNotes[3] : "MARK COPIED TO THE JOURNAL. THE CACHE WILL HOLD YOUR SUPPLIES.");
                RefreshCache();
            }
        }
        if (context.Length == 0) context = EchoInteraction(feet);
        if (Keyboard.current!=null && Keyboard.current.jKey.wasPressedThisFrame) journalOpen=!journalOpen;
        journalCard.SetActive(journalOpen);
        if (journalOpen) journal.text="HOLLOW JOURNAL   ·   J CLOSE\n\n" +
            (Chapter==0?"Read the first wall to begin.":string.Join("\n\n", WallNotes, 0, Chapter)) +
            (entrance.WaymarkCopied ? "\n\nRubbing filed for the next voyage." : "") +
            (entrance.EchoMask == 0 ? "" : "\n\nSurvey echoes   " + EchoCount() + " / 3");
        ShowObjective(context);
    }

    bool AtSurfaceLift(Vector3 feet)
    {
        if (Near(feet, EntranceExit, 5.5f) || Chapter == 4 && Near(feet, GalleryLift, 3.6f)) return true;
        for (int i = 0; i < ReturnLiftSites.Length && i < Chapter; i++)
            if (Near(feet, ReturnLiftSites[i], 2.4f)) return true;
        return false;
    }

    int EchoCount()
    {
        int count = 0;
        for (int i=0; i<echoes.Length; i++) if ((entrance.EchoMask & (1<<i)) != 0) count++;
        return count;
    }

    string EchoInteraction(Vector3 feet)
    {
        int index = Closest(feet, echoes, 2.8f);
        if (index >= 0)
        {
            if (GameControls.Down(GameControls.Command.Interact))
            {
                entrance.RecordEcho(index);
                RefreshEchoes();
                Notify("SURVEY ECHO   " + EchoCount() + " / 3\n" + EchoNotes[index], 6f);
                GameplayAudio.Play(GameplayAudio.Cue.Pickup, echoes[index].position, true);
            }
            return Time.unscaledTime < messageUntil ? "" : "LISTEN TO THE SURVEY ECHO";
        }
        if (Chapter != 4 || !Near(feet, echoCache.localPosition, 3.2f)) return "";
        if (GameControls.Down(GameControls.Command.Interact))
        {
            if (entrance.ClaimEchoCache()) Notify("SURVEYORS' CACHE\nSpeed Scroll added to Tools.");
            else Notify(entrance.EchoRewardTaken ? "The keeper's scroll has already been taken." : "Survey echoes found   " + EchoCount() + " / 3");
        }
        return Time.unscaledTime < messageUntil ? "" : "INSPECT THE SURVEYORS' CACHE";
    }

    void ShowObjective(string context)
    {
        string instruction = context.Length>0 ? GameUITheme.InteractPrompt(context) :
            Time.unscaledTime<messageUntil ? message : Hints[Chapter];
        string objective = entrance.WaymarkCopied ? "Return to Marshmallow Island" : Objectives[Chapter];
        if (entrance.WaymarkCopied && context.Length==0 && Time.unscaledTime>=messageUntil)
            instruction = entrance.RubbingReported ? "Use the surface lift or return to the entrance." :
                "Take the surface lift and show Pip the rubbing behind the cottage.";
        hud.text = "<size=15>MARSHMALLOW HOLLOW   /   " + (Chapter<4 ? (Chapter+1)+" OF 4" : "THE STRANGER'S MARK") + "</size>\n<b>" + objective + "</b>\n\n" +
            instruction + "\nJ  Journal   ·   " + GameControls.Prompt(GameControls.Command.Gravity) + "  Gravity";
    }

    static bool Near(Vector3 feet, Vector3 at, float radius)
    {
        var delta=feet-at;
        return Mathf.Abs(delta.y)<2f && delta.x*delta.x+delta.z*delta.z<radius*radius;
    }
    int Closest(Vector3 feet, Transform[] options, float radius)
    {
        int result=-1; float best=radius*radius;
        for (int i=0;i<options.Length;i++)
        {
            Vector3 point=transform.InverseTransformPoint(options[i].position);
            Vector3 delta=feet-point;
            float distance=delta.x*delta.x+delta.z*delta.z;
            if (Mathf.Abs(delta.y)<3.0f && distance<best) { best=distance; result=i; }
        }
        return result;
    }

    void TickSwitches(Vector3 feet)
    {
        int press=-1;
        for (int i=0;i<floorSwitches.Length;i++)
        {
            bool enabled = i < 2 ? Chapter == i : Chapter == 3;
            bool over=enabled && Near(feet,floorSwitches[i].localPosition,1.65f) && body.isGrounded;
            float depth=over ? (gravity.NormalGravity ? -.19f : -.063f) : 0;
            var surface = pressureFaces[i];
            if (i>=2)
            {
                var tint=guardian && guardian.CanOpen ? art.Mint : art.Copper;
                if (pressureRenderers[i].sharedMaterial!=tint) pressureRenderers[i].sharedMaterial=tint;
            }
            Vector3 p=surface.localPosition;
            p.y=Mathf.MoveTowards(p.y,-.025f+depth,Time.deltaTime*2.3f);
            surface.localPosition=p;
            if (over && gravity.NormalGravity) press=i;
        }
        if (press==pressedSwitch && (press<2 || !guardian || !guardian.CanOpen)) return;
        pressedSwitch=press;
        switch (press)
        {
            case 0:
                Advance(1,WallNotes[0]);
                break;
            case 1:
                if (prism[0]==PrismAnswer[0] && prism[1]==PrismAnswer[1] && prism[2]==PrismAnswer[2])
                    Advance(2,WallNotes[1]);
                else
                {
                    PuzzleErrors++;
                    Notify(PuzzleErrors >= 2 ? "PIP  ·  Wave faces east, Kiln faces west, and Island faces south." :
                        "PIP  ·  Check the surveyor's bearings. A mint light means that prism is aligned.");
                }
                break;
            case 2: case 3:
                if (guardian && !guardian.TryOpen())
                    Notify("PIP  ·  Wait for the floor wave to pass, then press the glowing switch.",2.3f);
                break;
        }
    }

    void RotatePrism(int i)
    {
        prism[i] = (prism[i] + 1) % 4;
        entrance.RecordPrismTurn(i, prism[i]);
        RefreshPrism(i);
        GameplayAudio.Play(GameplayAudio.Cue.Pickup,prisms[i].position,true);
    }

    void RefreshPrism(int i)
    {
        prisms[i].localRotation=Quaternion.Euler(0,90*prism[i],0);
        prismText[i].text="PRISM   "+Compass[prism[i]];
        prismGlows[i].SetActive(prism[i] == PrismAnswer[i]);
    }

    void SelectTile(Mark mark)
    {
        if (mark!=ArchiveAnswer[sequence])
        {
            sequence=0; PuzzleErrors++;
            entrance.RecordArchiveSteps(sequence);
            archiveStatus.text="CHRONICLE   0 / 3";
            Notify(PuzzleErrors>=2 ? "PIP  ·  The aircraft is first. Follow the falling figure to the slope." :
                "PIP  ·  Look at where the flight ends.");
            return;
        }
        sequence++;
        archiveStatus.text="CHRONICLE   "+sequence+" / 3";
        GameplayAudio.Play(GameplayAudio.Cue.Pickup,actor.transform.position,true);
        if (sequence==3) Advance(3,WallNotes[2]);
        else entrance.RecordArchiveSteps(sequence);
    }

    public void GuardianFell() => Advance(4,WallNotes[3]);
    public void Notify(string text, float duration=5.5f) { message=text; messageUntil=Time.unscaledTime+duration; }
    void Advance(int next, string note)
    {
        entrance.Advance(next);
        RefreshChapter();
        GameplayAudio.Play(GameplayAudio.Cue.Pickup,actor.transform.position,true);
        Notify(note,8);
    }
    void RefreshChapter()
    {
        if (renderedChapter==Chapter) return;
        renderedChapter=Chapter;
        for (int i=0;i<gates.Length;i++) gates[i].gameObject.SetActive(Chapter<=i);
        for (int i=0;i<captions.Length;i++) captions[i].SetActive(Chapter>i);
        shortcut.gameObject.SetActive(Chapter>=2);
        upperShortcut.gameObject.SetActive(Chapter>=2);
        if (Chapter>=3) archiveStatus.text="CHRONICLE   COMPLETE";
        RefreshCache();
    }
    void RefreshCache() => rewardInscription.text = entrance.RewardClaimed ? "RUBBING TAKEN" :
        entrance.WaymarkCopied ? (2-entrance.PacksTaken) + " HEALING SUPPLIES LEFT" : "THE STRANGER'S MARK";

    void MoveGuide(Vector3 feet)
    {
        if (!guide) return;
        Vector3 site;
        switch (Chapter)
        {
            case 0: site=new Vector3(-4,0,feet.z<12?9:20); break;
            case 1: site=feet.y>6.7f?new Vector3(-7,8,61):new Vector3(4,0,33); break;
            case 2: site=new Vector3(-7,8,82); break;
            case 3: site=new Vector3(-4.8f,8,95); break;
            default: site=new Vector3(-4.9f,8,143); break;
        }
        Vector3 at=transform.TransformPoint(site);
        if (Vector3.Distance(at,guide.position)>15)
            guide.position=at;
        else
            guide.position=Vector3.MoveTowards(guide.position,at,Time.deltaTime*5.1f);
        if (guideVisual) guideVisual.localPosition=Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time*4f))*.13f);
        var face=Vector3.ProjectOnPlane(actor.transform.position-guide.position,Vector3.up);
        if (face.sqrMagnitude>.01f) guide.rotation=Quaternion.LookRotation(face);
    }

    void AnimateHopper(Vector3 feet)
    {
        if (!hopper || !hopperAI || !hopperBody || !hopperAI.IsAlive || hopperTime>=1f) return;
        if (hopperTime<0)
        {
            if (Chapter!=1 || feet.z<31 || feet.z>42) return;
            hopperTime=0; hopperAI.enabled=false;
        }
        hopperTime=Mathf.Min(1,hopperTime+Time.deltaTime*.92f);
        var at=Vector3.Lerp(new Vector3(7.8f,-2,35.9f),new Vector3(7.5f,-.57f,39),hopperTime);
        at.y+=Mathf.Sin(hopperTime*Mathf.PI)*2.55f;
        hopperBody.Move(transform.TransformPoint(at)-hopper.position);
        if (hopperTime>=1) hopperAI.enabled=true;
    }

    void OnPlayerDeath()
    {
        if (InArena && Chapter==3) entrance.RecordGuardianDefeat();
    }
    void OnRespawn()
    {
        pressedSwitch=-1;
        if (guardian && Chapter==3) guardian.ResetFight();
    }
    void OnDestroy()
    {
        Unbind();
        art?.Dispose();
    }
}


