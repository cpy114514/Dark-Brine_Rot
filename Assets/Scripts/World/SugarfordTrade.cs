using System;
using Mavis;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SugarfordTrade : MonoBehaviour
{
    public enum Request { Seeds, Flour, Lamps, Orchard, Buns, Beacon }
    public enum Status { Available, Active, Ready, Complete, Locked }
    public enum Product { BerryTea, RifleAmmo, SpeedScroll, MarketPass }
    enum Interaction { None, Market, Resident, Seed, Lamp, Orchard, Buns, Beacon }

    [Serializable]
    public sealed class Progress
    {
        public int tokens, accepted, completed, seeds, lamps, circuit, litCircuits, orchard, buns, beacon;
        // Zero leaves the tracker empty. Other values are the request index plus one.
        public int tracked;
        public bool marketPass;
    }

    const int AllStops = 7;
    const int FinalTwoStops = 6;
    const int FittedBeacon = 3;
    const int MaxTokens = 9999;
    const int MaxScrolls = 1000;
    const int AmmoPerBox = 30;
    const float UseRadius = 4.7f;
    static readonly string[] RequestNames =
        { "Seeds for Spring", "Flour for the Market", "Light the Lanes", "The First Shoots", "Morning Buns", "A Light for Late Arrivals" };
    static readonly string[] ResidentNames = { "Flora", "Taffy", "Wick" };
    static readonly int[] Owners = { 0, 1, 2, 0, 1, 2 };
    static readonly string[] Stories =
    {
        "The wind scattered my seed crates. Bring the three crates back so I can plant the next orchard.",
        "Our market is out of flour. Help finish the supply run from Windward Mill to the bakery.",
        "The village paths are hard to see after dusk. Light the three lanterns on today's round.",
        "I sowed the seeds you brought back. Take a pail from the garden barrel and water both beds. I want to see something growing there by spring.",
        "The first batch is out of the oven! Flora and Wick start work early and forget breakfast. Pick up two buns from my bench and take one to each of them.",
        "The gate lamp's lens cracked. When fog rolls in, the last travelers can't see the way home. I left a spare lens in the tool chest by the old kiln."
    };
    static readonly string[] HandIn =
    {
        null, null, null,
        "Look at those first shoots. The bees will be back before we know it. They know this hill better than I do.",
        "Flora asked for the recipe, and Wick finally sat down for five minutes. I'll count that as a good morning.",
        "That light used to guide me home when I was small. I'm glad it can do the same for someone else tonight."
    };
    static readonly int[] Rewards = { 5, 6, 3, 4, 5, 5 };
    static readonly int[] Prices = { 2, 3, 4, 9 };

    [SerializeField] Transform merchant;
    [SerializeField] Transform[] residents, seedCrates, lamps;
    [SerializeField] GameObject[] lampLights;
    [SerializeField] Transform mill, bunBench;
    [SerializeField] Transform[] orchardStops, beaconStops;
    [SerializeField] GameObject[] shoots, deliveredBuns;
    [SerializeField] GameObject bunTray, spareLens, gateLight;
    Progress progress = new Progress();
    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    SahurRifleCombat rifle;
    SahurWeaponLoadout weapons;
    EquipmentInventory inventory;
    EquipmentItem scroll;
    WindwardSupplyRun delivery;
    SkyboardReward board;
    SugarfordTradeUI ui;
    string message;
    float messageUntil;
    int lastInteraction = -1;
    bool circuitPaidThisVisit;
    static int lastMenuFrame = -1;
    static SugarfordTrade openTrade;

    public static bool IsOpen => openTrade;
    public static bool BlocksInput => IsOpen || lastMenuFrame == Time.frameCount;
    public int Tokens => progress.tokens;
    public bool HasMarketPass => progress.marketPass;
    public int Circuit => progress.circuit;
    public Request? Tracked => progress.tracked > 0 ? (Request)(progress.tracked - 1) : null;
    public Transform Merchant => merchant;
    public Transform Resident(Request request) => residents[Owner(request)];
    public Transform TrackedTarget => Tracked.HasValue ? Target(Tracked.Value) : null;
    public static int RequestCount => RequestNames.Length;
    internal static int Owner(Request request) => Owners[(int)request];
    internal static Request ResidentRequest(int resident, int slot) => (Request)(resident + slot * ResidentNames.Length);
    public static string Title(Request request) => RequestNames[(int)request];
    public static string ResidentName(Request request) => ResidentNames[Owner(request)];
    public string Story(Request request) =>
        GetStatus(request) == Status.Complete && HandIn[(int)request] != null ? HandIn[(int)request] : Stories[(int)request];
    public static int Reward(Request request) => Rewards[(int)request];
    static int Flag(Request request) => 1 << (int)request;
    public bool CanTrack(Request request) => GetStatus(request) is Status.Available or Status.Active or Status.Ready;

    internal Request PreferredRequest(int resident)
    {
        var first = ResidentRequest(resident, 0);
        var next = ResidentRequest(resident, 1);
        if (GetStatus(next) is Status.Active or Status.Ready) return next;
        if (GetStatus(first) is Status.Active or Status.Ready) return first;
        return GetStatus(next) == Status.Available ? next : first;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { openTrade = null; lastMenuFrame = -1; }

    void Start()
    {
        player = FindFirstObjectByType<ThirdPersonPlayerController>();
        if (!player || !merchant || !mill || !bunBench || !bunTray || !spareLens || !gateLight ||
            !Valid(residents, 3) || !Valid(seedCrates, 3) || !Valid(lamps, 6) || !Valid(lampLights, 6) ||
            !Valid(orchardStops, 3) || !Valid(beaconStops, 2) || !Valid(shoots, 2) || !Valid(deliveredBuns, 2))
        {
            Debug.LogError("Sugarford Trade is missing its player or village anchors.", this);
            enabled = false;
            return;
        }
        body = player.GetComponent<CharacterController>();
        health = player.GetComponent<PlayerHealth>();
        rifle = player.GetComponent<SahurRifleCombat>();
        weapons = player.GetComponent<SahurWeaponLoadout>();
        inventory = player.GetComponent<EquipmentInventory>();
        scroll = Resources.Load<EquipmentItem>(SkyboardReward.ScrollItemPath);
        delivery = FindFirstObjectByType<WindwardSupplyRun>();
        board = FindFirstObjectByType<SkyboardReward>();
        ui = new SugarfordTradeUI(this);
        RefreshProps();
    }

    static bool Valid<T>(T[] items, int length) where T : UnityEngine.Object =>
        items != null && items.Length == length && Array.TrueForAll(items, item => item != null);

    public Progress Capture() => new Progress
    {
        tokens = progress.tokens, accepted = progress.accepted, completed = progress.completed, seeds = progress.seeds,
        lamps = progress.lamps, circuit = progress.circuit, litCircuits = progress.litCircuits,
        orchard = progress.orchard, buns = progress.buns, beacon = progress.beacon,
        tracked = progress.tracked, marketPass = progress.marketPass
    };

    public void RestoreProgress(Progress saved)
    {
        if (saved == null) saved = new Progress();
        int mask = (1 << RequestCount) - 1;
        int completed = saved.completed & mask & ~Flag(Request.Lamps);
        int accepted = saved.accepted & mask & ~completed;
        progress = new Progress
        {
            tokens = Mathf.Clamp(saved.tokens, 0, MaxTokens),
            completed = completed, accepted = accepted,
            seeds = (accepted & Flag(Request.Seeds)) != 0 ? saved.seeds & AllStops : 0,
            lamps = (accepted & Flag(Request.Lamps)) != 0 ? saved.lamps & AllStops : 0,
            orchard = (accepted & Flag(Request.Orchard)) != 0 && (saved.orchard & 1) != 0 ? saved.orchard & AllStops : 0,
            buns = (accepted & Flag(Request.Buns)) != 0 && (saved.buns & 1) != 0 ? saved.buns & AllStops : 0,
            beacon = (accepted & Flag(Request.Beacon)) != 0 && (saved.beacon & 1) != 0 ? saved.beacon & FittedBeacon : 0,
            circuit = saved.circuit & 1, litCircuits = saved.litCircuits & 3,
            tracked = Mathf.Clamp(saved.tracked, 0, RequestCount), marketPass = saved.marketPass
        };
        if (Tracked.HasValue && !CanTrack(Tracked.Value)) progress.tracked = 0;
        RefreshProps();
        ui?.Refresh();
    }

    public Status GetStatus(Request request)
    {
        int flag = Flag(request);
        if ((progress.completed & flag) != 0) return Status.Complete;
        if (!Unlocked(request)) return Status.Locked;
        if ((progress.accepted & flag) == 0) return Status.Available;
        return ObjectiveComplete(request) ? Status.Ready : Status.Active;
    }

    bool Unlocked(Request request) => request switch
    {
        Request.Orchard => (progress.completed & Flag(Request.Seeds)) != 0,
        Request.Buns => (progress.completed & Flag(Request.Flour)) != 0,
        Request.Beacon => progress.litCircuits != 0,
        _ => true
    };

    static string Requirement(Request request) => request switch
    {
        Request.Orchard => "Finish Seeds for Spring first.",
        Request.Buns => "Finish Flour for the Market first.",
        Request.Beacon => "Turn in a lantern round for Wick first.",
        _ => ""
    };

    bool ObjectiveComplete(Request request)
    {
        switch (request)
        {
            case Request.Seeds: return progress.seeds == AllStops;
            case Request.Flour: return delivery && delivery.Completed;
            case Request.Lamps: return progress.lamps == AllStops;
            case Request.Orchard: return progress.orchard == AllStops;
            case Request.Buns: return progress.buns == AllStops;
            case Request.Beacon: return progress.beacon == FittedBeacon;
            default: return false;
        }
    }

    public string Objective(Request request)
    {
        switch (GetStatus(request))
        {
            case Status.Available: return "Talk to " + ResidentName(request) + " in Sugarford.";
            case Status.Ready: return "Return to " + ResidentName(request) + " for your tokens.";
            case Status.Complete: return "Reward collected.";
            case Status.Locked: return Requirement(request);
        }
        switch (request)
        {
            case Request.Seeds: return $"Collect seed crates around Sugarford ({CountStops(progress.seeds)}/3).";
            case Request.Flour: return "Complete the Windward Supply Run at the mill.";
            case Request.Lamps: return $"Light the lanterns on {CircuitName} ({CountStops(progress.lamps)}/3).";
            case Request.Orchard: return progress.orchard == 0 ? "Get water from Flora's barrel." :
                $"Water the garden beds ({CountStops(progress.orchard & FinalTwoStops)}/2).";
            case Request.Buns: return progress.buns == 0 ? "Pick up the buns at Taffy's bench." :
                $"Bring breakfast to {RemainingBunRecipients()}.";
            default: return progress.beacon == 0 ? "Get the spare lens from Wick's tool chest by the old kiln." :
                "Fit the lens in the lamp at the village gate.";
        }
    }

    public string CircuitName => progress.circuit == 0 ? "Market Lane" : "Garden Lane";
    static int CountStops(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
    string RemainingBunRecipients() => (progress.buns & FinalTwoStops) switch { 2 => "Wick", 4 => "Flora", _ => "Flora and Wick" };

    public Transform Target(Request request)
    {
        if (GetStatus(request) != Status.Active) return Resident(request);
        switch (request)
        {
            case Request.Seeds: return NearestUnfinished(seedCrates, 0, progress.seeds);
            case Request.Flour: return delivery && delivery.MapAnchor ? delivery.MapAnchor : mill;
            case Request.Lamps: return NearestUnfinished(lamps, progress.circuit * 3, progress.lamps);
            case Request.Orchard: return progress.orchard == 0 ? orchardStops[0] : NearestUnfinished(orchardStops, 0, progress.orchard);
            case Request.Buns:
                if (progress.buns == 0) return bunBench;
                return (progress.buns & 2) == 0 ? residents[0] : residents[2];
            default: return beaconStops[progress.beacon == 0 ? 0 : 1];
        }
    }

    Transform NearestUnfinished(Transform[] sites, int start, int mask)
    {
        Vector3 here = player ? player.transform.position : merchant.position;
        Transform nearest = null;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            if ((mask & (1 << i)) != 0) continue;
            var site = sites[start + i];
            float candidate = (site.position - here).sqrMagnitude;
            if (candidate >= distance) continue;
            distance = candidate;
            nearest = site;
        }
        return nearest;
    }

    public static bool ReservesInteractionFor(ThirdPersonPlayerController actor)
    {
        var trade = FindFirstObjectByType<SugarfordTrade>();
        return trade && trade.player == actor && (BlocksInput || trade.lastInteraction == Time.frameCount ||
            (trade.CanApproach && trade.InteractionAtFeet().action != Interaction.None));
    }

    bool CanApproach => player && player.isActiveAndEnabled && body && body.enabled && health && health.currentHealth > 0 &&
        Time.timeScale > 0 && !GameUITheme.ModalOpen && !player.Swimming && !player.IsDodging && !player.ExternalControlLock && !player.ExternalMovementLock &&
        !SecondIslandAwakening.BlocksInputFor(player) && !MarshmallowChallengeGuide.AnyConversation &&
        !MarshmallowHollowEntrance.Contains(player) && !SkyboardRingRally.IsRacing(player) && !(board && board.Flying);

    (Interaction action, int index, Transform site) InteractionAtFeet()
    {
        (Interaction action, int index, Transform site) closest = default;
        var feet = body.bounds.center;
        feet.y = body.bounds.min.y;
        float nearest = UseRadius * UseRadius;
        void Consider(Transform site, Interaction action, int index = 0)
        {
            Vector3 delta = site.position - feet;
            float distance = delta.x * delta.x + delta.z * delta.z;
            if (distance >= nearest || Mathf.Abs(delta.y) > 3.6f) return;
            nearest = distance;
            closest = (action, index, site);
        }
        Consider(merchant, Interaction.Market);
        for (int i = 0; i < residents.Length; i++) Consider(residents[i], Interaction.Resident, i);
        if (GetStatus(Request.Seeds) == Status.Active)
            for (int i = 0; i < 3; i++)
                if ((progress.seeds & (1 << i)) == 0) Consider(seedCrates[i], Interaction.Seed, i);
        if (GetStatus(Request.Lamps) == Status.Active)
            for (int i = 0; i < 3; i++)
                if ((progress.lamps & (1 << i)) == 0) Consider(lamps[progress.circuit * 3 + i], Interaction.Lamp, i);
        if (GetStatus(Request.Orchard) == Status.Active)
        {
            if (progress.orchard == 0) Consider(orchardStops[0], Interaction.Orchard);
            else
                for (int i = 1; i < orchardStops.Length; i++)
                    if ((progress.orchard & (1 << i)) == 0) Consider(orchardStops[i], Interaction.Orchard, i);
        }
        if (GetStatus(Request.Buns) == Status.Active && progress.buns == 0) Consider(bunBench, Interaction.Buns);
        if (GetStatus(Request.Beacon) == Status.Active)
        {
            int stop = progress.beacon == 0 ? 0 : 1;
            Consider(beaconStops[stop], Interaction.Beacon, stop);
        }
        return closest;
    }

    void Update()
    {
        if (ui == null) return;
        if (openTrade == this)
        {
            if (!player || !player.isActiveAndEnabled || !body.enabled || health.currentHealth <= 0 ||
                PlayerDeathRespawn.IsOpen || GameControls.Down(GameControls.Command.Cancel) || GameControls.Down(GameControls.Command.Pause))
                Close();
            return;
        }
        if (!CanApproach)
        {
            ui.ShowHud(null, null);
            return;
        }

        var (action, index, site) = InteractionAtFeet();
        string verb = action switch
        {
            Interaction.Market => "Browse Sugarford Market",
            Interaction.Resident => "Talk to " + ResidentNames[index],
            Interaction.Seed => "Pick up seed crate",
            Interaction.Lamp => "Light the lantern",
            Interaction.Orchard => index == 0 ? "Fill the watering pail" : "Water the garden bed",
            Interaction.Buns => "Pick up Taffy's buns",
            Interaction.Beacon => index == 0 ? "Take the spare lens" : "Fit the spare lens",
            _ => null
        };
        string prompt = verb != null ? GameControls.Prompt(GameControls.Command.Interact) + "   " + verb : null;
        string tracker = Time.unscaledTime < messageUntil ? message : TrackSummary();
        ui.ShowHud(prompt, tracker);
        if (!site || Cursor.lockState != CursorLockMode.Locked || !GameControls.Down(GameControls.Command.Interact)) return;

        lastInteraction = Time.frameCount;
        if (action == Interaction.Market) Open(-1);
        else if (action == Interaction.Resident) Open(index);
        else WorkAtSite(action, index, site.position);
    }

    void WorkAtSite(Interaction action, int index, Vector3 position)
    {
        var before = Capture();
        int flag = 1 << index;
        Request request;
        switch (action)
        {
            case Interaction.Seed: progress.seeds |= flag; request = Request.Seeds; break;
            case Interaction.Lamp: progress.lamps |= flag; request = Request.Lamps; break;
            case Interaction.Orchard: progress.orchard |= flag; request = Request.Orchard; break;
            case Interaction.Buns: progress.buns = 1; request = Request.Buns; break;
            case Interaction.Beacon: progress.beacon |= flag; request = Request.Beacon; break;
            default: return;
        }
        if (!Commit(before)) return;
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, position, true);
        Notice(Title(request) + "\n" + Objective(request));
    }

    string TrackSummary()
    {
        if (!Tracked.HasValue) return null;
        var request = Tracked.Value;
        var target = Target(request);
        if (!target) return null;
        int distance = Mathf.RoundToInt(Vector3.Distance(player.transform.position, target.position));
        return $"{Title(request)}   ·   {distance} m\n{Objective(request)}";
    }

    void Open(int resident)
    {
        circuitPaidThisVisit = false;
        openTrade = this;
        lastMenuFrame = Time.frameCount;
        GameControls.ConsumeMenuInput();
        ui.Open(resident);
    }

    internal void Close()
    {
        if (openTrade != this) return;
        openTrade = null;
        lastMenuFrame = Time.frameCount;
        GameControls.ConsumeMenuInput();
        ui.Close();
    }

    void OnDisable() => Close();

    internal void Track(Request request)
    {
        if (openTrade != this || !CanTrack(request)) return;
        var before = Capture();
        progress.tracked = Tracked == request ? 0 : (int)request + 1;
        if (Commit(before)) Notice(progress.tracked == 0 ? "Request tracking cleared." : "Now tracking " + Title(request) + ".");
    }

    static int BunFlag(int resident) => resident switch { 0 => 2, 2 => 4, _ => 0 };

    internal bool CanGiveBun(int resident)
    {
        int flag = BunFlag(resident);
        return flag != 0 && GetStatus(Request.Buns) == Status.Active &&
            (progress.buns & 1) != 0 && (progress.buns & flag) == 0;
    }

    internal void GiveBun(int resident)
    {
        if (openTrade != this || ui.OpenResident != resident || !CanGiveBun(resident)) return;
        var before = Capture();
        progress.buns |= BunFlag(resident);
        if (!Commit(before)) return;
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, residents[resident].position, true);
        Notice(resident == 0 ? "Flora: A warm bun! I'll save half for after the watering." :
            "Wick: Taffy remembered. I'll eat it before I climb another ladder.");
    }

    internal bool CanActOn(Request request)
    {
        var state = GetStatus(request);
        return state == Status.Ready || state == Status.Available && !(request == Request.Lamps && circuitPaidThisVisit);
    }

    internal void RequestAction(Request request)
    {
        if (openTrade != this || ui.OpenResident != Owner(request) || ui.OpenRequest != request || !CanActOn(request)) return;
        var state = GetStatus(request);
        var before = Capture();
        int flag = Flag(request);
        if (state == Status.Available)
        {
            progress.accepted |= flag;
            progress.tracked = (int)request + 1;
            if (request == Request.Lamps) progress.litCircuits &= ~(1 << progress.circuit);
            if (Commit(before)) Notice("Request accepted.\n" + Objective(request));
            return;
        }
        int reward = Reward(request);
        if (progress.tokens > MaxTokens - reward) { Notice("Your token pouch is full. Spend some at the market."); return; }
        progress.tokens += reward;
        progress.accepted &= ~flag;
        if (request == Request.Lamps)
        {
            progress.lamps = 0;
            progress.litCircuits |= 1 << progress.circuit;
            progress.circuit ^= 1;
        }
        else
        {
            progress.completed |= flag;
            if (request == Request.Seeds) progress.seeds = 0;
            if (request == Request.Orchard) progress.orchard = 0;
            if (request == Request.Buns) progress.buns = 0;
            if (request == Request.Beacon) progress.beacon = 0;
        }
        if (Tracked == request) progress.tracked = 0;
        if (Commit(before))
        {
            circuitPaidThisVisit = request == Request.Lamps;
            ui.Refresh();
            GameplayAudio.Play(GameplayAudio.Cue.Pickup, Resident(request).position, true);
            Notice($"+{reward} Sugar Tokens. Request complete.");
        }
    }

    public int Price(Product product) => Prices[(int)product] - (HasMarketPass && product != Product.MarketPass ? 1 : 0);

    public string PurchaseBlock(Product product)
    {
        switch (product)
        {
            case Product.BerryTea:
                if (!health || health.currentHealth >= health.maxHealth) return "Health is already full.";
                break;
            case Product.RifleAmmo:
                // The player bootstrap can attach the combat component after the market starts.
                if (!rifle && player) rifle = player.GetComponent<SahurRifleCombat>();
                if (!weapons && player) weapons = player.GetComponent<SahurWeaponLoadout>();
                if (!rifle || !weapons || !weapons.HasM4A1) return "Requires the M4A1.";
                if (rifle.ReserveRounds > SahurRifleCombat.ReserveCapacity - AmmoPerBox) return "Needs space for 30 reserve rounds.";
                break;
            case Product.SpeedScroll:
                if (!inventory || !scroll) return "Speed Scroll unavailable.";
                if (inventory.Count(scroll) >= MaxScrolls) return "Your scroll stack is full.";
                break;
            case Product.MarketPass:
                if (HasMarketPass) return "Already owned.";
                break;
        }
        return Tokens < Price(product) ? "Not enough Sugar Tokens." : null;
    }

    internal void Purchase(Product product)
    {
        if (openTrade != this || !ui.Shopping) return;
        string block = PurchaseBlock(product);
        if (block != null) { Notice(block); return; }
        var before = Capture();
        progress.tokens -= Price(product);
        Action undo = null;
        switch (product)
        {
            case Product.BerryTea:
                float previousHealth = health.currentHealth;
                health.currentHealth = Mathf.Min(health.maxHealth, previousHealth + health.maxHealth * .5f);
                undo = () => health.currentHealth = previousHealth;
                break;
            case Product.RifleAmmo:
                int previousMagazine = rifle.Rounds, previousReserve = rifle.ReserveRounds;
                rifle.AddReserveAmmo(AmmoPerBox);
                undo = () => rifle.RestoreAmmo(previousMagazine, previousReserve);
                break;
            case Product.SpeedScroll:
                int count = inventory.Count(scroll);
                inventory.RestoreStack(scroll, count + 1);
                undo = () => inventory.TryConsume(scroll);
                break;
            case Product.MarketPass:
                progress.marketPass = true;
                break;
        }
        if (!Commit(before, undo)) return;
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, merchant.position, true);
        Notice(SugarfordTradeUI.ProductName(product) + " purchased.");
    }

    bool Commit(Progress before, Action undo = null)
    {
        if (!GameSaveManager.SaveCurrentGame())
        {
            progress = before;
            undo?.Invoke();
            Notice("Could not save the change. Try again.");
            return false;
        }
        RefreshProps();
        ui.Refresh();
        return true;
    }

    void Notice(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 4.5f;
        ui?.ShowNotice(text);
    }

    void RefreshProps()
    {
        if (seedCrates == null || lamps == null || lampLights == null) return;
        bool searching = GetStatus(Request.Seeds) == Status.Active;
        for (int i = 0; i < seedCrates.Length; i++)
            if (seedCrates[i]) seedCrates[i].gameObject.SetActive(searching && (progress.seeds & (1 << i)) == 0);
        for (int i = 0; i < lampLights.Length; i++)
            if (lampLights[i])
            {
                int circuit = i / 3;
                bool lit = (progress.litCircuits & (1 << circuit)) != 0 ||
                    circuit == progress.circuit && (progress.lamps & (1 << (i % 3))) != 0;
                lampLights[i].SetActive(lit);
            }
        if (shoots != null)
            for (int i = 0; i < shoots.Length; i++)
                if (shoots[i]) shoots[i].SetActive(GetStatus(Request.Orchard) == Status.Complete || (progress.orchard & (2 << i)) != 0);
        if (deliveredBuns != null)
            for (int i = 0; i < deliveredBuns.Length; i++)
                if (deliveredBuns[i]) deliveredBuns[i].SetActive(GetStatus(Request.Buns) == Status.Complete || (progress.buns & (2 << i)) != 0);
        if (bunTray) bunTray.SetActive(GetStatus(Request.Buns) == Status.Active && progress.buns == 0);
        if (spareLens) spareLens.SetActive(GetStatus(Request.Beacon) == Status.Active && progress.beacon == 0);
        if (gateLight) gateLight.SetActive(GetStatus(Request.Beacon) == Status.Complete || progress.beacon == FittedBeacon);
    }
}
