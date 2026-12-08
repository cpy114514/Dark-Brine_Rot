using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mavis;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-40)]
[DisallowMultipleComponent]
public sealed class ChristmasGiftHunt : MonoBehaviour
{
    [Serializable] public sealed class Progress
    {
        public bool started, companionOwned;
        public bool summoned = true;
        public List<string> opened = new List<string>();
    }
    sealed class Gift
    {
        public Transform root;
        public string key;
        public Bounds bounds;
        public Vector3 scale;
    }
    [SerializeField] GameObject companionPrefab;
    [SerializeField] Progress progress = new Progress();
    readonly List<Gift> gifts = new List<Gift>();
    readonly List<Transform> residents = new List<Transform>();
    ThirdPersonPlayerController player;
    CharacterController body;
    PlayerHealth health;
    SkyboardReward board;
    ChristmasCompanion companion;
    Canvas canvas;
    GameObject promptPanel, progressPanel;
    Text promptText, progressText;
    SecondIslandDialogue dialogue;
    bool ready, talking, ownsLock, opening;
    float noticeUntil, nextHud;
    string notice = "";
    public bool Started => progress.started;
    public bool CompanionOwned => progress.companionOwned;
    public int GiftCount => gifts.Count;
    public int OpenedCount => gifts.Count(g => progress.opened.Contains(g.key));

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        player = FindFirstObjectByType<ThirdPersonPlayerController>();
        if (!player || !companionPrefab) { Debug.LogError("Christmas Gift Hunt needs its player and companion prefab.", this); enabled = false; yield break; }
        body = player.GetComponent<CharacterController>();
        health = player.GetComponent<PlayerHealth>();
        board = FindFirstObjectByType<SkyboardReward>();
        var village = FindFirstObjectByType<FriendlyMarshmallowVillage>();
        if (village)
            foreach (Transform child in village.transform)
                if (child != village.Guide && (child.name == "Mint friendly resident" || child.name == "Sky friendly resident"))
                    residents.Add(child);
        foreach (var site in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (site.gameObject.scene != gameObject.scene ||
                !(site.name.StartsWith("KayKit - Present ", StringComparison.Ordinal) || site.name.StartsWith("Kenney - Present ", StringComparison.Ordinal))) continue;
            var renderers = site.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            Vector3 p = site.position;
            string key = site.name + "@" + Mathf.RoundToInt(p.x * 100).ToString(CultureInfo.InvariantCulture) + ":" + Mathf.RoundToInt(p.z * 100).ToString(CultureInfo.InvariantCulture);
            gifts.Add(new Gift { root = site, key = key, bounds = bounds, scale = site.localScale });
        }
        gifts.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
        if (gifts.Count == 0 || residents.Count == 0) { Debug.LogError("Christmas Gift Hunt could not find its idle residents or scene presents.", this); enabled = false; yield break; }
        BuildUi();
        ready = true;
        ApplyProgress();
    }

    public Progress Capture() => new Progress
    {
        started = progress.started, companionOwned = progress.companionOwned,
        summoned = progress.summoned, opened = new List<string>(progress.opened ?? new List<string>())
    };
    public void RestoreProgress(Progress saved)
    {
        if (saved == null) return;
        progress = new Progress { started = saved.started || saved.companionOwned, companionOwned = saved.companionOwned,
            summoned = saved.summoned, opened = (saved.opened ?? new List<string>()).Distinct().ToList() };
        if (ready) ApplyProgress();
    }
    void ApplyProgress()
    {
        if (progress.opened == null) progress.opened = new List<string>();
        foreach (var gift in gifts)
            if (gift.root) { gift.root.localScale = gift.scale; gift.root.gameObject.SetActive(!progress.opened.Contains(gift.key)); }
        if (progress.companionOwned) EnsureCompanion();
    }
    void EnsureCompanion()
    {
        if (!companion)
        {
            var obj = Instantiate(companionPrefab, player.transform.position, companionPrefab.transform.rotation, transform);
            obj.name = "Linkuriboh - Christmas companion";
            companion = obj.GetComponent<ChristmasCompanion>();
            if (!companion) { Debug.LogError("The Christmas companion prefab has no flight component.", obj); Destroy(obj); return; }
            companion.Bind(player.transform);
        }
        companion.gameObject.SetActive(progress.summoned);
    }
    bool CanInteract => ready && player && player.isActiveAndEnabled && body && body.enabled &&
        (!health || health.currentHealth > 0) && Time.timeScale > 0 && !GameUITheme.ModalOpen &&
        !player.ExternalControlLock && !player.ExternalMovementLock && !player.Swimming && !player.IsDodging &&
        !SecondIslandAwakening.BlocksInputFor(player) && !MarshmallowChallengeGuide.AnyConversation &&
        !MarshmallowHollowEntrance.Contains(player) && !SkyboardRingRally.IsRacing(player) && !(board && board.Flying);
    Vector3 Feet => new Vector3(player.transform.position.x, body.bounds.min.y + .8f, player.transform.position.z);
    Transform NearbyResident()
    {
        Transform closest = null;
        float distance = 4.5f * 4.5f;
        foreach (var resident in residents)
        {
            if (!resident || !resident.gameObject.activeInHierarchy) continue;
            float d = (Feet - (resident.position + Vector3.up * .8f)).sqrMagnitude;
            if (d < distance) { distance = d; closest = resident; }
        }
        return closest;
    }
    Gift NearbyGift()
    {
        if (!progress.started || progress.companionOwned || opening) return null;
        Gift closest = null;
        float distance = 2.8f * 2.8f;
        foreach (var gift in gifts)
        {
            if (!gift.root || progress.opened.Contains(gift.key)) continue;
            float d = (Feet - gift.bounds.ClosestPoint(Feet)).sqrMagnitude;
            if (d < distance) { distance = d; closest = gift; }
        }
        return closest;
    }
    void Update()
    {
        if (!ready) return;
        if (talking && (!player || !player.isActiveAndEnabled || health && health.currentHealth <= 0))
        { StopAllCoroutines(); EndTalk(); }
        bool allowed = CanInteract;
        Transform resident = allowed ? NearbyResident() : null;
        Gift gift = allowed ? NearbyGift() : null;
        if (Time.unscaledTime >= nextHud)
        {
            nextHud = Time.unscaledTime + .15f;
            string interaction = gift != null ? GameControls.Prompt(GameControls.Command.Interact) + "  Open present" :
                resident ? GameControls.Prompt(GameControls.Command.Interact) + "  Talk to marshmallow" : "";
            promptPanel.SetActive(interaction.Length > 0);
            promptText.text = interaction;
            bool show = allowed && (progress.started && !progress.companionOwned || Time.unscaledTime < noticeUntil);
            progressPanel.SetActive(show);
            progressText.text = Time.unscaledTime < noticeUntil ? notice : "CHRISTMAS WISHES\nPresents opened  " + OpenedCount + " / " + GiftCount + "\nOpen the wrapped presents around the island.";
        }
        if (!allowed) return;
        if (progress.companionOwned && Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
        {
            bool before = progress.summoned;
            progress.summoned = !before;
            if (!GameSaveManager.SaveCurrentGame()) { progress.summoned = before; Say("Could not save. Please try again."); return; }
            EnsureCompanion();
            Say(progress.summoned ? "Linkuriboh is flying with you.\nP  Send companion home" : "Linkuriboh is resting.\nP  Call companion");
        }
        if (!GameControls.Down(GameControls.Command.Interact)) return;
        if (gift != null)
        { GameControls.ConsumeMenuInput(); OpenGift(gift); }
        else if (resident)
        { GameControls.ConsumeMenuInput(); StartCoroutine(Talk(resident)); }
    }
    IEnumerator Talk(Transform resident)
    {
        talking = ownsLock = true;
        player.ExternalControlLock = player.ExternalMovementLock = true;
        promptPanel.SetActive(false);
        dialogue = gameObject.AddComponent<SecondIslandDialogue>();
        SecondIslandDialogue.Line[] lines;
        if (!progress.started)
            lines = new[] {
                new SecondIslandDialogue.Line(true, "Merry Christmas! A little visitor left wrapped presents all around our island."),
                new SecondIslandDialogue.Line(true, "Would you help open every present? There are " + GiftCount + " to find. You can take your time; I will remember which ones you opened."),
                new SecondIslandDialogue.Line(true, "Open the last one and our visitor, Linkuriboh, will become your flying companion. Let's make a Christmas wish together!") };
        else if (!progress.companionOwned)
            lines = new[] { new SecondIslandDialogue.Line(true, "You have opened " + OpenedCount + " of " + GiftCount + " presents. Look for the wrapped boxes around the island. Every one holds a little Christmas wish.") };
        else
            lines = new[] { new SecondIslandDialogue.Line(true, "You found every Christmas wish! Take good care of Linkuriboh. Press P whenever you want to call your companion or let it rest.") };
        yield return dialogue.Play(canvas.transform, lines, resident.name.StartsWith("Mint") ? "MINT" : "SKY");
        EndTalk();
        if (!progress.started)
        {
            progress.started = true;
            if (!GameSaveManager.SaveCurrentGame()) { progress.started = false; Say("Could not save the request. Talk to me again."); }
            else Say("Christmas Wishes started.\nOpen all " + GiftCount + " wrapped presents around the island.");
        }
        EndTalk();
        GameControls.ConsumeMenuInput();
    }
    void EndTalk()
    {
        if (dialogue) Destroy(dialogue);
        dialogue = null;
        talking = false;
        if (ownsLock && player) player.ExternalControlLock = player.ExternalMovementLock = false;
        ownsLock = false;
    }
    void OpenGift(Gift gift)
    {
        progress.opened.Add(gift.key);
        bool finished = OpenedCount == GiftCount;
        if (finished) { progress.companionOwned = true; progress.summoned = true; }
        if (!GameSaveManager.SaveCurrentGame())
        {
            progress.opened.Remove(gift.key);
            if (finished) progress.companionOwned = false;
            Say("Could not save this present. Please try again.");
            return;
        }
        GameplayAudio.Play(GameplayAudio.Cue.Pickup, gift.root.position, true);
        StartCoroutine(Unwrap(gift));
        if (finished)
        {
            EnsureCompanion();
            Say("Every Christmas wish found!\nLinkuriboh joined you.  P  Call / rest");
        }
        else Say("A Christmas wish!  " + OpenedCount + " / " + GiftCount + " presents opened.");
    }
    IEnumerator Unwrap(Gift gift)
    {
        opening = true;
        float elapsed = 0;
        while (elapsed < .55f && gift.root)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / .55f);
            float scale = t < .25f ? 1f + t * .32f : Mathf.Lerp(1.08f, 0, (t - .25f) / .75f);
            gift.root.localScale = gift.scale * scale;
            yield return null;
        }
        if (gift.root) gift.root.gameObject.SetActive(false);
        opening = false;
    }
    void Say(string text) { notice = text; noticeUntil = Time.unscaledTime + 9f; nextHud = 0; }
    void BuildUi()
    {
        var ui = new GameObject("Christmas Wishes UI", typeof(RectTransform), typeof(Canvas));
        ui.transform.SetParent(transform, false);
        canvas = ui.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 930;
        GameUITheme.Scale(canvas);
        var prompt = GameUITheme.Rect(ui.transform, "Nearby conversation", new Vector2(.5f, 0), new Vector2(540, 54));
        prompt.anchoredPosition = new Vector2(0, 137);
        GameUITheme.Image(prompt, new Color(.04f, .10f, .08f, .95f));
        promptText = GameUITheme.Label(prompt, "Interaction", 22, new Vector2(0, -27), new Vector2(510, 48), TextAnchor.MiddleCenter);
        promptPanel = prompt.gameObject; promptPanel.SetActive(false);
        var card = GameUITheme.Rect(ui.transform, "Christmas progress", new Vector2(1, 0), new Vector2(455, 104));
        card.pivot = Vector2.one; card.anchoredPosition = new Vector2(-24, 178);
        GameUITheme.Image(card, new Color(.055f, .12f, .095f, .94f));
        progressText = GameUITheme.Label(card, "Christmas wishes", 22, new Vector2(-209, -52), new Vector2(418, 94), TextAnchor.MiddleLeft);
        progressPanel = card.gameObject; progressPanel.SetActive(false);
    }
    void OnDisable()
    {
        StopAllCoroutines(); EndTalk();
        if (companion) Destroy(companion.gameObject);
    }
}
