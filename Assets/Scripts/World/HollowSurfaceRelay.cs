using Mavis;
using UnityEngine;
using UnityEngine.UI;
using Mark = MarshmallowHollowArt.Mark;

/// <summary>The surface receivers close the Hollow investigation after Pip reads the rubbing.</summary>
[DisallowMultipleComponent]
public sealed class HollowSurfaceRelay : MonoBehaviour
{
    const int WaymarkReceiver = 1;
    const string Record = "SURVEY RECORD RECOVERED\nThe receiver was listening before the crash. Its destination was erased from the log.";
    static readonly Mark[] Marks = { Mark.Kiln, Mark.Waymark, Mark.Wave };
    static readonly string[] Names = { "Kiln Receiver", "Waymark Receiver", "Wave Receiver" };
    // Route around the west side of the cave arch before climbing to the receivers.
    static readonly Vector2[] TrailOffsets =
    {
        new Vector2(-19.5f, -37f), new Vector2(-23.5f, -29f),
        new Vector2(-18.5f, -16f), new Vector2(-11.5f, -9f)
    };

    readonly Transform[] receivers = new Transform[3];
    MarshmallowHollowEntrance entrance;
    CharacterController body;
    GameObject energized, trail, rubbing;
    LineRenderer beam;
    Text caption, inscription;
    string feedback;
    int feedbackReceiver;
    float feedbackUntil, beamUntil;

    public static HollowSurfaceRelay Build(MarshmallowHollowEntrance entrance, ThirdPersonPlayerController player,
        Collider terrain, MarshmallowHollowArt art, Vector3 terrace)
    {
        var heading = Vector3.ProjectOnPlane(terrace - entrance.transform.position, Vector3.up);
        if (heading.sqrMagnitude < .01f) heading = entrance.transform.forward;
        var root = MarshmallowHollowArt.Node(entrance.transform, "Sugarford Signal Terrace", Vector3.zero);
        root.SetPositionAndRotation(terrace, Quaternion.LookRotation(heading));
        var relay = root.gameObject.AddComponent<HollowSurfaceRelay>();
        relay.entrance = entrance;
        relay.body = player.GetComponent<CharacterController>();
        if (relay.BuildReceivers(terrain, art))
        {
            relay.BuildTrail(terrain, art);
            return relay;
        }
        Destroy(root.gameObject);
        return null;
    }

    bool BuildReceivers(Collider terrain, MarshmallowHollowArt art)
    {
        for (int i = 0; i < receivers.Length; i++)
        {
            var site = transform.TransformPoint(new Vector3((i - 1) * 6.2f, 0, 0));
            if (!Ground(terrain, site, out var floor)) return false;
            var receiver = MarshmallowHollowArt.Node(transform, Names[i], Vector3.zero);
            receiver.position = floor;
            receivers[i] = receiver;
            art.Stratum(receiver, "Buried receiver footing", new Vector3(0,.3f,0), new Vector3(3.4f,1.35f,3.5f), art.Stone, true);
            art.Box(receiver, "Copper cabinet", new Vector3(0,1.75f,.16f), new Vector3(2.4f,2.0f,1.45f), art.Copper);
            art.Box(receiver, "Enamel face", new Vector3(0,1.83f,-.62f), new Vector3(2.05f,1.66f,.19f), art.Shadow, false);
            art.Glyph(receiver, Marks[i], new Vector3(0,1.86f,-.74f), .82f, art.Amber);
            art.Box(receiver, "Receiver stem", new Vector3(0,2.99f,.18f), new Vector3(.27f,1.42f,.24f), art.Copper);
            art.Crystal(receiver, new Vector3(0,3.82f,.18f), .82f, art.Ink);
        }

        var waymark = receivers[WaymarkReceiver];
        var canopy = MarshmallowHollowArt.Node(waymark, "Powered receiver", new Vector3(0,3.88f,.18f));
        art.Crystal(canopy, Vector3.up * .06f, .96f, art.Mint);
        art.Illuminate(canopy, Vector3.up * .2f, new Color(.50f,1f,.78f), 6.3f, 2.2f);
        energized = canopy.gameObject;
        energized.SetActive(false);
        beam = canopy.gameObject.AddComponent<LineRenderer>();
        beam.useWorldSpace = false;
        beam.positionCount = 2;
        beam.SetPosition(0, Vector3.up * .28f);
        beam.SetPosition(1, new Vector3(12f,36f,42f));
        beam.startWidth = .28f;
        beam.endWidth = .04f;
        beam.sharedMaterial = art.Mint;
        beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.enabled = false;

        var sign = MarshmallowHollowArt.Node(transform, "Signal Terrace records", new Vector3(0,0,3.05f));
        art.Box(sign, "Sign pillars", new Vector3(0,1.95f,.25f), new Vector3(.75f,4.1f,.62f), art.Copper);
        inscription = art.Panel(sign, "SUGARFORD SIGNAL TERRACE", Vector3.up * 4.18f, 6.5f, .87f);
        BuildHud();
        return true;
    }

    void BuildTrail(Collider terrain, MarshmallowHollowArt art)
    {
        var route = MarshmallowHollowArt.Node(transform, "Signal Terrace waymarkers", Vector3.zero);
        trail = route.gameObject;
        for (int i = 0; i < TrailOffsets.Length; i++)
        {
            Vector2 offset = TrailOffsets[i];
            var site = transform.position + new Vector3(offset.x, 0, offset.y);
            if (!Ground(terrain, site, out var floor)) continue;

            Vector2 next = i + 1 < TrailOffsets.Length ? TrailOffsets[i + 1] : Vector2.zero;
            Vector2 direction = next - offset;
            var post = MarshmallowHollowArt.Node(route, "Mint trail post", Vector3.zero);
            post.SetPositionAndRotation(floor, Quaternion.LookRotation(new Vector3(direction.x, 0, direction.y)));
            art.Box(post, "Stone footing", new Vector3(0,.12f,0), new Vector3(.78f,.48f,.78f), art.Stone);
            art.Box(post, "Post", new Vector3(0,1.14f,0), new Vector3(.26f,2.38f,.30f), art.Copper);
            art.Crystal(post, Vector3.up * 2.55f, .62f, art.Mint);
            art.Panel(post, "↑  SIGNAL TERRACE", new Vector3(0,1.91f,-.23f), 2.68f, .44f);
        }
        trail.SetActive(false);

        var rubbingSite = transform.TransformPoint(new Vector3(-2.9f,0,-5.5f));
        if (!Ground(terrain, rubbingSite, out var rubbingFloor)) return;
        var stand = MarshmallowHollowArt.Node(transform, "Pip's rubbing display", Vector3.zero);
        stand.position = rubbingFloor;
        art.Stratum(stand, "Rubbing stand", new Vector3(0,.93f,.10f), new Vector3(1.3f,2.1f,1.25f), art.Stone, true);
        art.Box(stand, "Rubbing frame", new Vector3(0,1.85f,-.56f), new Vector3(1.55f,1.45f,.16f), art.Shadow, false);
        art.Glyph(stand, Mark.Waymark, new Vector3(0,1.87f,-.67f), .85f, art.Mint);
        art.Panel(stand, "PIP'S RUBBING", new Vector3(0,2.72f,-.53f), 2.36f, .45f);
        rubbing = stand.gameObject;
        rubbing.SetActive(false);
    }

    static bool Ground(Collider terrain, Vector3 site, out Vector3 floor)
    {
        var bounds = terrain.bounds;
        var origin = new Vector3(site.x, bounds.max.y + 2f, site.z);
        bool found = terrain.Raycast(new Ray(origin, Vector3.down), out var hit, bounds.size.y + 4f);
        floor = hit.point;
        return found;
    }

    void BuildHud()
    {
        var root = new GameObject("Surface relay guidance", typeof(RectTransform), typeof(Canvas));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;
        GameUITheme.Scale(canvas);
        var panel = GameUITheme.Rect(root.transform, "Relay card", new Vector2(.5f,0), new Vector2(755,87));
        panel.anchoredPosition = new Vector2(0,113);
        GameUITheme.Image(panel, GameUITheme.Surface);
        caption = GameUITheme.Label(panel, "Receiver prompt", 22, new Vector2(0,-43), new Vector2(720,82), TextAnchor.MiddleCenter);
        panel.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!caption || !entrance || !body) return;
        bool calibrated = entrance.RelayCalibrated;
        bool reported = entrance.RubbingReported;
        bool showTrail = reported && !calibrated;
        if (trail && trail.activeSelf != showTrail) trail.SetActive(showTrail);
        if (rubbing && rubbing.activeSelf != reported) rubbing.SetActive(reported);
        if (energized.activeSelf != calibrated)
        {
            energized.SetActive(calibrated);
            inscription.text = calibrated ? "SIGNAL RECORD RECOVERED" : "SUGARFORD SIGNAL TERRACE";
        }
        beam.enabled = calibrated && Time.unscaledTime < beamUntil;
        if (!entrance.CanAct() || entrance.Inside || !reported) { Show(""); return; }

        int index = NearestReceiver();
        if (index < 0) { Show(""); return; }
        bool interact = body.isGrounded && GameControls.Down(GameControls.Command.Interact);
        if (calibrated)
        {
            if (index != WaymarkReceiver) { Show(""); return; }
            Show(interact || Time.unscaledTime < feedbackUntil ? Record :
                GameControls.Prompt(GameControls.Command.Interact) + "   READ THE SURVEY RECORD");
            if (interact) feedbackUntil = Time.unscaledTime + 7f;
            return;
        }
        if (interact) Tune(index);
        Show(Time.unscaledTime < feedbackUntil && index == feedbackReceiver ? feedback :
            GameControls.Prompt(GameControls.Command.Interact) + "   CHECK THIS RECEIVER\nCompare its mark with Pip's rubbing.");
    }

    int NearestReceiver()
    {
        Vector3 feet = new Vector3(body.bounds.center.x, body.bounds.min.y, body.bounds.center.z);
        int index = -1;
        float nearest = 3.65f * 3.65f;
        for (int i = 0; i < receivers.Length; i++)
        {
            float distance = (feet - receivers[i].position).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            index = i;
        }
        return index;
    }

    void Tune(int index)
    {
        feedbackReceiver = index;
        if (index == WaymarkReceiver && entrance.CalibrateRelay())
        {
            feedback = Record;
            feedbackUntil = Time.unscaledTime + 9f;
            beamUntil = Time.unscaledTime + 4f;
            GameplayAudio.Play(GameplayAudio.Cue.Pickup, receivers[index].position, true);
            return;
        }
        feedback = "THAT MARK DOESN'T MATCH\nLook for the diamond crossed by a short line.";
        feedbackUntil = Time.unscaledTime + 3.4f;
    }

    void Show(string message)
    {
        bool visible = message.Length > 0;
        var panel = caption.transform.parent.gameObject;
        if (panel.activeSelf != visible) panel.SetActive(visible);
        if (visible && caption.text != message) caption.text = message;
    }
}
