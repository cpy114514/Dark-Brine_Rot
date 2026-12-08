using Mavis;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Three optional excursions on the outside of Marshmallow Island.</summary>
[DisallowMultipleComponent]
public sealed class RimExpedition : MonoBehaviour
{
    public static readonly string[] Names = { "Cloudstep Bluff", "Wafer Crest", "Amber Shore" };
    public Transform[] villageStops, rimStops, finishLifts, trailheads, arrivals;
    public Collider[] westPads;
    public Transform[] eastGates, southLookouts;
    public GameObject[] westLights, eastLights, southLights;
    public const float EastTimeLimit = 46f;
    const int West = 0, East = 1, South = 2;
    const float UseRadius = 5.4f;
    static readonly string[] ShoreNotes = { "The shoreline stones were cut before the island rose.", "Old ferry chains still point toward the southern sky.", "A surveyor crossed out the island's original name." };

    public int ClearedMask { get; private set; }
    public int SurveyMask { get; private set; }
    public float CrestBest { get; private set; }
    public int ActiveTrail { get; private set; } = -1;
    public int NextCheckpoint { get; private set; }
    public int MissedJumps { get; private set; }
    public Transform MapStop(int trail) => trailheads[trail];
    public bool Cleared(int trail) => (ClearedMask & (1 << trail)) != 0;

    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    SkyboardReward skyboard;
    MarshmallowTraversal traversal;
    EquipmentInventory inventory;
    EquipmentItem scroll;
    Text caption;
    float timeLeft, feedbackUntil, travelUntil;
    string feedback = "";

    void Start()
    {
        player = FindFirstObjectByType<ThirdPersonPlayerController>();
        if (!player) { enabled = false; return; }
        body = player.GetComponent<CharacterController>();
        health = player.GetComponent<PlayerHealth>();
        traversal = player.GetComponent<MarshmallowTraversal>();
        inventory = player.GetComponent<EquipmentInventory>();
        skyboard = FindFirstObjectByType<SkyboardReward>();
        scroll = Resources.Load<EquipmentItem>(SkyboardReward.ScrollItemPath);
        var canvas = new GameObject("Island rim HUD", typeof(RectTransform), typeof(Canvas));
        canvas.transform.SetParent(transform, false);
        var overlay = canvas.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 79;
        GameUITheme.Scale(overlay);
        var panel = GameUITheme.Rect(canvas.transform, "Rim trail card", new Vector2(.5f, 0), new Vector2(730, 76));
        panel.anchoredPosition = new Vector2(0, 137);
        GameUITheme.Image(panel, GameUITheme.Surface);
        caption = GameUITheme.Label(panel, "Rim trail text", 22, new Vector2(0, -38), new Vector2(694, 70), TextAnchor.MiddleCenter);
        panel.gameObject.SetActive(false);
        RefreshLights();
    }

    public void RestoreProgress(int cleared, int survey, float best)
    {
        ClearedMask = cleared & 7;
        SurveyMask = (Cleared(South) ? 7 : survey) & 7;
        CrestBest = best > 0 && best <= EastTimeLimit ? best : 0;
        RefreshLights();
    }

    bool Available => player && player.isActiveAndEnabled && body && body.enabled && health && health.currentHealth > 0 &&
        Time.timeScale > 0 &&
        !player.Swimming && !player.ExternalControlLock && !player.ExternalMovementLock && !GameUITheme.ModalOpen &&
        !PlayerDeathRespawn.IsOpen && !SecondIslandAwakening.BlocksInputFor(player) &&
        !MarshmallowHollowEntrance.Contains(player) && !SkyboardRingRally.IsRacing(player) && !(skyboard && skyboard.Flying);

    void Update()
    {
        if (!Available)
        {
            if (ActiveTrail >= 0 && (health && health.currentHealth <= 0 || skyboard && skyboard.Flying)) ResetTrail();
            Draw("");
            return;
        }
        var feet = new Vector3(body.bounds.center.x, body.bounds.min.y, body.bounds.center.z);
        if (Time.deltaTime > 0) UpdateTrail(feet);
        string prompt = Time.time < feedbackUntil ? feedback : TrailStatus();
        if (body.isGrounded && Time.time >= travelUntil && Cursor.lockState == CursorLockMode.Locked)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                if (Near(feet, villageStops[i])) { Interact("TAKE THE LIFT TO " + Names[i].ToUpperInvariant(), () => Travel(arrivals[i])); return; }
                if (Near(feet, rimStops[i]) || Near(feet, finishLifts[i])) { Interact("RETURN TO SUGARFORD", () => Travel(villageStops[i])); return; }
                if (i != South && Near(feet, trailheads[i]) && ActiveTrail != i)
                {
                    string action = i == West ? "START CLOUDSTEP BLUFF" : "START WAFER CREST RUN";
                    if (i == East && CrestBest > 0) action += $"   ·   BEST {CrestBest:0.0}s";
                    Interact(action, () => Begin(i));
                    return;
                }
            }
            for (int i = 0; i < southLookouts.Length; i++)
            {
                if ((SurveyMask & (1 << i)) != 0 || !Near(feet, southLookouts[i])) continue;
                Interact("READ THE SHORE MARKER", () => ReadMarker(i));
                return;
            }
        }
        Draw(prompt);
    }

    static bool Near(Vector3 feet, Transform point) => (feet - point.position).sqrMagnitude < UseRadius * UseRadius;
    void Interact(string title, System.Action action)
    {
        Draw(GameControls.Prompt(GameControls.Command.Interact) + "   " + title);
        if (GameControls.Down(GameControls.Command.Interact)) action();
    }

    void Travel(Transform destination)
    {
        ResetTrail();
        feedbackUntil = 0;
        RestoreFooting(destination.position, destination.rotation);
        travelUntil = Time.time + .55f;
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, destination.position, true);
        GameSaveManager.RequestAutosave();
    }

    void Begin(int trail)
    {
        if (trail == West && traversal && traversal.NormalGravity)
        {
            Tell("CLOUDSTEP BLUFF\n" + GameControls.Prompt(GameControls.Command.Gravity) + "  Switch to low gravity, then start again.");
            travelUntil = Time.time + 1.9f;
            return;
        }
        ActiveTrail = trail;
        NextCheckpoint = 0;
        MissedJumps = 0;
        timeLeft = EastTimeLimit;
        feedbackUntil = 0;
        RefreshLights();
    }

    void UpdateTrail(Vector3 feet)
    {
        if (ActiveTrail == West)
        {
            if (Vector3.ProjectOnPlane(feet - trailheads[West].position, Vector3.up).sqrMagnitude > 125f * 125f)
            { ResetTrail(); return; }
            var pad = westPads[NextCheckpoint];
            if (body.isGrounded && pad.Raycast(new Ray(feet + Vector3.up * .35f, Vector3.down), out _, .70f))
            {
                NextCheckpoint++;
                if (NextCheckpoint == westPads.Length) Finish(West);
                else RefreshLights();
            }
            else if (feet.y < trailheads[West].position.y - 11f && player.VerticalSpeed < 0 && !body.isGrounded)
            {
                MissedJumps++;
                Vector3 safe = NextCheckpoint == 0 ? trailheads[West].position : westPads[NextCheckpoint - 1].bounds.center;
                if (NextCheckpoint > 0) safe.y = westPads[NextCheckpoint - 1].bounds.max.y;
                Vector3 ahead = pad.bounds.center - safe; ahead.y = 0;
                RestoreFooting(safe, ahead.sqrMagnitude > .05f ? Quaternion.LookRotation(ahead) : trailheads[West].rotation);
                Tell(MissedJumps >= 3 ? "Try aiming at the centre of the lit ledge before jumping." : "Missed jump. Back at your last ledge.", 2f);
            }
        }
        else if (ActiveTrail == East)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0)
            {
                ResetTrail();
                RestoreFooting(trailheads[East].position, trailheads[East].rotation);
                Tell("WAFER CREST\nTime ran out. Try the run again at the board.");
                travelUntil = Time.time + 1.9f;
                return;
            }
            Vector3 delta = feet - eastGates[NextCheckpoint].position;
            if (Mathf.Abs(delta.y) > 6 || delta.x * delta.x + delta.z * delta.z > 6.1f * 6.1f) return;
            NextCheckpoint++;
            if (NextCheckpoint == eastGates.Length)
            {
                float elapsed = EastTimeLimit - timeLeft;
                if (CrestBest <= 0 || elapsed < CrestBest) CrestBest = elapsed;
                Finish(East, $"   ·   {elapsed:0.0}s");
            }
            else RefreshLights();
        }
    }

    void ReadMarker(int marker)
    {
        SurveyMask |= 1 << marker;
        if (SurveyMask == 7) { Finish(South, "\n" + ShoreNotes[marker]); return; }
        Tell("AMBER SHORE\n" + ShoreNotes[marker], 5f);
        RefreshLights();
        GameSaveManager.RequestAutosave();
    }

    void Finish(int trail, string result = "")
    {
        bool first = !Cleared(trail);
        ClearedMask |= 1 << trail;
        bool grant = first && inventory && scroll;
        if (grant) inventory.RestoreStack(scroll, inventory.Count(scroll) + 1);
        ResetTrail();
        Tell(Names[trail].ToUpperInvariant() + " CLEARED" + result + (grant ? "\nSpeed Scroll added to Tools." : ""), 5f);
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, player.transform.position, true);
        GameSaveManager.RequestAutosave();
    }

    void ResetTrail()
    {
        ActiveTrail = -1;
        NextCheckpoint = 0;
        RefreshLights();
    }

    void RefreshLights()
    {
        for (int i = 0; i < westLights.Length; i++) westLights[i].SetActive(ActiveTrail == West && i == NextCheckpoint);
        for (int i = 0; i < eastLights.Length; i++) eastLights[i].SetActive(ActiveTrail == East && i == NextCheckpoint);
        for (int i = 0; i < southLights.Length; i++) southLights[i].SetActive((SurveyMask & (1 << i)) == 0);
    }

    string TrailStatus()
    {
        if (ActiveTrail == West) return $"CLOUDSTEP BLUFF\n{NextCheckpoint}/{westPads.Length} ledges   ·   Land on the lit ledge";
        if (ActiveTrail == East) return $"WAFER CREST   ·   {Mathf.CeilToInt(timeLeft)}s\n{NextCheckpoint}/{eastGates.Length} gates   ·   Run between the lit posts";
        return "";
    }

    void Tell(string message, float seconds = 4f) { feedback = message; feedbackUntil = Time.time + seconds; }
    void Draw(string message)
    {
        if (!caption) return;
        bool show = !string.IsNullOrEmpty(message);
        caption.transform.parent.gameObject.SetActive(show);
        if (show && caption.text != message) caption.text = message;
    }

    float FootOffset => -(body.center.y - body.height * .5f) * Mathf.Abs(player.transform.lossyScale.y);
    void RestoreFooting(Vector3 ground, Quaternion rotation) => player.RestoreSavedPose(ground + Vector3.up * (.09f + FootOffset), rotation);

    public bool SafeSavePose(ThirdPersonPlayerController actor, out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = default;
        if (ActiveTrail != West || player != actor || !body) return false;
        position = trailheads[West].position + Vector3.up * (.09f + FootOffset);
        rotation = trailheads[West].rotation;
        return true;
    }
}
