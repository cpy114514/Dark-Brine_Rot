using Mavis;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WindwardSupplyRun : MonoBehaviour
{
    [SerializeField] Transform mill, windbreak, depot;
    [SerializeField] GameObject millCrate, windbreakCrate, deliveredCrate, carriedCrate;
    [SerializeField] GameObject windbreakFlag, depotFlag;
    const float UseRadius = 5f;

    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    SkyboardReward skyboard;
    EquipmentInventory inventory;
    EquipmentItem scroll;
    Text caption;
    float feedbackUntil;
    string feedback;
    int lastInteractionFrame = -1;

    public bool Completed { get; private set; }
    public bool Carrying { get; private set; }
    public bool ReachedWindbreak { get; private set; }
    public Transform MapAnchor
    {
        get
        {
            if (Completed || (Carrying && ReachedWindbreak)) return depot;
            return ReachedWindbreak || Carrying ? windbreak : mill;
        }
    }

    Vector3 Feet
    {
        get
        {
            float height = body.height * Mathf.Abs(player.transform.lossyScale.y);
            return player.transform.TransformPoint(body.center) - Vector3.up * (height * .5f);
        }
    }

    public static bool ReservesInteractionFor(ThirdPersonPlayerController actor)
    {
        var run = FindFirstObjectByType<WindwardSupplyRun>();
        if (!run || run.player != actor || !run.body || !run.body.enabled) return false;
        if (run.lastInteractionFrame == Time.frameCount) return true;
        if (run.Completed) return false;
        if (!run.Carrying) return Near(run.Feet, run.ReachedWindbreak ? run.windbreak : run.mill);
        return run.ReachedWindbreak && Near(run.Feet, run.depot);
    }

    void Start()
    {
        player = FindFirstObjectByType<ThirdPersonPlayerController>();
        if (!player || !mill || !windbreak || !depot) { enabled = false; return; }
        body = player.GetComponent<CharacterController>();
        health = player.GetComponent<PlayerHealth>();
        inventory = player.GetComponent<EquipmentInventory>();
        skyboard = FindFirstObjectByType<SkyboardReward>();
        scroll = Resources.Load<EquipmentItem>(SkyboardReward.ScrollItemPath);

        var canvas = new GameObject("Windward supply HUD", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 79;
        GameUITheme.Scale(canvas);
        var panel = GameUITheme.Rect(canvas.transform, "Windward supply card", new Vector2(.5f, 0), new Vector2(640, 70));
        panel.anchoredPosition = new Vector2(0, 137);
        GameUITheme.Image(panel, GameUITheme.Surface);
        caption = GameUITheme.Label(panel, "Delivery text", 21, new Vector2(0, -35), new Vector2(610, 68), TextAnchor.MiddleCenter);
        Draw(null);
        RefreshProps();
    }

    public void RestoreProgress(bool completed)
    {
        Completed = completed;
        Carrying = ReachedWindbreak = false;
        feedbackUntil = 0;
        RefreshProps();
    }

    void Update()
    {
        if (!player || !body || !health) return;
        bool airborneTool = (skyboard && skyboard.Flying) || SkyboardRingRally.IsRacing(player);
        bool dead = health.currentHealth <= 0 || PlayerDeathRespawn.IsOpen;
        bool underground = MarshmallowHollowEntrance.Contains(player);
        var feet = Feet;
        if (Carrying && (dead || underground || airborneTool || player.IsDodging || player.Swimming ||
            ((feet - mill.position).sqrMagnitude > 105f * 105f && (feet - depot.position).sqrMagnitude > 70f * 70f)))
        {
            Carrying = false;
            Tell(ReachedWindbreak ? "The crate is waiting at the windbreak." : "The crate is back at the mill.");
            RefreshProps();
        }

        if (!body.enabled || dead || underground || airborneTool || player.Swimming || Time.timeScale <= 0 ||
            player.ExternalControlLock || player.ExternalMovementLock || GameUITheme.ModalOpen || SecondIslandAwakening.BlocksInputFor(player))
        {
            Draw(null);
            return;
        }

        if (Time.time < feedbackUntil) { Draw(feedback); return; }
        if (Completed) { Draw(null); return; }
        if (!Carrying)
        {
            var pickup = ReachedWindbreak ? windbreak : mill;
            if (Near(feet, pickup))
            {
                Draw(InteractLabel + "  PICK UP THE FLOUR\nCarry it on foot. Rolling drops the crate.");
                if (GameControls.Down(GameControls.Command.Interact))
                {
                    lastInteractionFrame = Time.frameCount;
                    Carrying = true;
                    RefreshProps();
                    GameplayAudio.Play(GameplayAudio.Cue.Pickup, pickup.position, true);
                }
            }
            else Draw(null);
            return;
        }

        if (!ReachedWindbreak && Near(feet, windbreak))
        {
            ReachedWindbreak = true;
            RefreshProps();
            Tell("WINDBREAK REACHED\nTake the flour up to the bakery shelter.");
            return;
        }
        if (ReachedWindbreak && Near(feet, depot))
        {
            Draw(InteractLabel + "  DELIVER THE FLOUR");
            if (GameControls.Down(GameControls.Command.Interact)) Deliver();
            return;
        }

        var next = ReachedWindbreak ? depot : windbreak;
        int distance = Mathf.CeilToInt(Vector3.Distance(feet, next.position));
        Draw($"WINDWARD SUPPLY RUN   ·   {distance} m\n{(ReachedWindbreak ? "Reach the bakery shelter" : "Follow the orchard path to the windbreak")}");
    }

    void LateUpdate()
    {
        if (!Carrying || !carriedCrate || !body) return;
        float height = body.height * Mathf.Abs(player.transform.lossyScale.y);
        var facing = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
        var position = player.transform.TransformPoint(body.center) + Vector3.up * (height * .08f) - facing * (height * .37f);
        carriedCrate.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
    }

    void Deliver()
    {
        lastInteractionFrame = Time.frameCount;
        bool grant = inventory && scroll;
        if (grant) inventory.RestoreStack(scroll, inventory.Count(scroll) + 1);
        Completed = true;
        Carrying = false;
        RefreshProps();
        Tell("FLOUR DELIVERED" + (grant ? "\nSpeed Scroll added to Tools." : ""));
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, depot.position, true);
        GameSaveManager.RequestAutosave();
    }

    static bool Near(Vector3 feet, Transform station) => (feet - station.position).sqrMagnitude <= UseRadius * UseRadius;
    static string InteractLabel => GameControls.Prompt(GameControls.Command.Interact);

    void RefreshProps()
    {
        if (millCrate) millCrate.SetActive(!Completed && !Carrying && !ReachedWindbreak);
        if (windbreakCrate) windbreakCrate.SetActive(!Completed && !Carrying && ReachedWindbreak);
        if (deliveredCrate) deliveredCrate.SetActive(Completed);
        if (carriedCrate) carriedCrate.SetActive(Carrying);
        if (windbreakFlag) windbreakFlag.SetActive(Carrying && !ReachedWindbreak);
        if (depotFlag) depotFlag.SetActive(Carrying && ReachedWindbreak);
    }

    void Tell(string message) { feedback = message; feedbackUntil = Time.time + 2f; }

    void Draw(string message)
    {
        if (!caption) return;
        bool visible = !string.IsNullOrEmpty(message);
        if (caption.transform.parent.gameObject.activeSelf != visible) caption.transform.parent.gameObject.SetActive(visible);
        if (visible && caption.text != message) caption.text = message;
    }
}
