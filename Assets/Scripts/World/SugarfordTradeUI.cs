using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

internal sealed class SugarfordTradeUI
{
    enum Page { Shop, Requests, Resident }

    static readonly Color Shade = new Color(.025f, .035f, .03f, .81f);
    static readonly Color Slate = new Color(.052f, .12f, .094f, .98f);
    static readonly Color Wood = new Color(.36f, .22f, .13f);
    static readonly Color Paper = new Color(.97f, .94f, .83f);
    static readonly Color Muted = new Color(.75f, .83f, .74f);
    static readonly Color Gold = new Color(1f, .81f, .40f);
    static readonly string[] ProductNames = { "Berry Tea", "M4A1 Ammunition", "Speed Scroll", "Market Pass" };
    static readonly string[] Descriptions =
    {
        "Drink now to restore up to half your maximum health.",
        "Adds 30 rounds to your rifle reserve.",
        "Adds one scroll to Tools. Use it to cut a tool cooldown by 20 minutes.",
        "A permanent discount of one Sugar Token on every supply."
    };

    readonly SugarfordTrade trade;
    readonly GameObject modal;
    readonly RectTransform window;
    readonly Text title, subtitle, balance, notice;
    readonly GameObject shop, journal, residentPage;
    readonly Button shopTab, journalTab, closeButton;
    readonly Text[] prices = new Text[4], purchaseStates = new Text[4];
    readonly Button[] buy = new Button[4];
    readonly Text[] requestDescriptions = new Text[SugarfordTrade.RequestCount];
    readonly Button[] track = new Button[SugarfordTrade.RequestCount];
    readonly Text[] trackLabels = new Text[SugarfordTrade.RequestCount];
    readonly Text residentTitle, residentStory, residentObjective, residentReward, actionLabel, residentTrackLabel;
    readonly Button requestAction, residentTrack, bunAction;
    readonly Button[] residentTabs = new Button[2];
    readonly Text[] residentTabLabels = new Text[2];
    readonly GameObject prompt, tracker;
    readonly Text promptText, trackerText;
    float previousTimeScale;
    CursorLockMode previousCursor;
    bool previousCursorVisible;
    GameObject previousSelection;
    Page currentPage;

    public int OpenResident { get; private set; } = -1;
    public SugarfordTrade.Request OpenRequest { get; private set; }
    public bool Shopping => currentPage == Page.Shop && OpenResident < 0;
    public static string ProductName(SugarfordTrade.Product product) => ProductNames[(int)product];

    public SugarfordTradeUI(SugarfordTrade trade)
    {
        this.trade = trade;
        var canvas = CreateCanvas("Sugarford Market and Requests", trade.transform, 940, true);
        var overlay = Box(canvas.transform, "Market modal", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.AddComponent<Image>().color = Shade;
        modal = overlay.gameObject;
        var frame = Box(overlay, "Market wood frame", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1068, 692));
        GameUITheme.Image(frame, Wood);
        window = Box(frame, "Market slate", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1052, 676));
        GameUITheme.Image(window, Slate);
        title = Label(window, "Market title", "", 41, new Vector2(-483, 278), new Vector2(640, 65), Paper, true);
        subtitle = Label(window, "Market subtitle", "", 22, new Vector2(-483, 236), new Vector2(660, 35), Muted);
        balance = Label(window, "Token balance", "", 27, new Vector2(208, 267), new Vector2(267, 51), Gold, true, TextAnchor.MiddleRight);
        closeButton = Button(window, "Close market", "Close", new Vector2(424, -290), new Vector2(132, 47), trade.Close, out _);
        notice = Label(window, "Market feedback", "", 21, new Vector2(-483, -288), new Vector2(770, 62), Gold);

        shopTab = Button(window, "Shop tab", "Shop", new Vector2(-411, 175), new Vector2(144, 42), () => SetPage(Page.Shop), out _);
        journalTab = Button(window, "Requests tab", "Resident requests", new Vector2(-230, 175), new Vector2(202, 42), () => SetPage(Page.Requests), out _);
        residentTabs[0] = Button(window, "Resident main request", "", new Vector2(-329, 175), new Vector2(306, 42),
            () => SelectRequest(SugarfordTrade.ResidentRequest(OpenResident, 0)), out residentTabLabels[0]);
        residentTabs[1] = Button(window, "Resident follow-up request", "", new Vector2(-15, 175), new Vector2(306, 42),
            () => SelectRequest(SugarfordTrade.ResidentRequest(OpenResident, 1)), out residentTabLabels[1]);

        shop = MakePage("Supplies");
        journal = MakePage("Request journal");
        residentPage = MakePage("Resident dialogue");
        for (int i = 0; i < ProductNames.Length; i++)
        {
            var product = (SugarfordTrade.Product)i;
            int y = 105 - i * 100;
            var row = Row(shop.transform, ProductNames[i], y, 87);
            Label(row, "Product", ProductNames[i], 25, new Vector2(-446, 18), new Vector2(520, 34), Paper, true);
            Label(row, "Description", Descriptions[i], 19, new Vector2(-446, -19), new Vector2(514, 46), Muted);
            prices[i] = Label(row, "Price", "", 22, new Vector2(192, 17), new Vector2(154, 32), Gold, true, TextAnchor.MiddleCenter);
            purchaseStates[i] = Label(row, "Availability", "", 17, new Vector2(192, -21), new Vector2(193, 42), Muted, false, TextAnchor.MiddleCenter);
            buy[i] = Button(row, "Buy " + ProductNames[i], "Buy", new Vector2(388, 0), new Vector2(148, 48), () => trade.Purchase(product), out _);
        }
        for (int i = 0; i < requestDescriptions.Length; i++)
        {
            var request = (SugarfordTrade.Request)i;
            var row = Row(journal.transform, SugarfordTrade.Title(request), 118 - i * 68, 62);
            Label(row, "Request", SugarfordTrade.Title(request), 23, new Vector2(-446, 12), new Vector2(592, 28), Paper, true);
            requestDescriptions[i] = Label(row, "Request progress", "", 18, new Vector2(-446, -15), new Vector2(733, 25), Muted);
            track[i] = Button(row, "Track " + SugarfordTrade.Title(request), "Track", new Vector2(388, 0), new Vector2(148, 43), () => trade.Track(request), out trackLabels[i]);
        }

        var card = Row(residentPage.transform, "Request details", -51, 390);
        residentTitle = Label(card, "Request title", "", 36, new Vector2(-442, 141), new Vector2(874, 60), Paper, true);
        residentStory = Label(card, "Resident words", "", 26, new Vector2(-442, 61), new Vector2(860, 102), Paper);
        residentObjective = Label(card, "Current objective", "", 23, new Vector2(-442, -29), new Vector2(850, 65), Muted);
        residentReward = Label(card, "Request reward", "", 24, new Vector2(-442, -91), new Vector2(600, 48), Gold, true);
        requestAction = Button(card, "Accept or deliver request", "Accept request", new Vector2(-336, -148), new Vector2(224, 55),
            () => trade.RequestAction(OpenRequest), out actionLabel);
        residentTrack = Button(card, "Track this request", "Track", new Vector2(-138, -148), new Vector2(152, 55),
            () => trade.Track(OpenRequest), out residentTrackLabel);
        bunAction = Button(card, "Give breakfast bun", "Give breakfast bun", new Vector2(316, -148), new Vector2(241, 55),
            () => trade.GiveBun(OpenResident), out _);

        modal.SetActive(false);
        var hud = CreateCanvas("Sugarford request HUD", trade.transform, 83, false);
        prompt = MakeHud(hud.transform, "Sugarford interaction", new Vector2(.5f, 0), new Vector2(0, 137), new Vector2(548, 54), 22, out promptText);
        tracker = MakeHud(hud.transform, "Sugarford tracker", new Vector2(1, 1), new Vector2(-213, -273), new Vector2(391, 89), 20, out trackerText);
    }

    public void Open(int resident)
    {
        OpenResident = resident;
        if (resident >= 0) OpenRequest = trade.PreferredRequest(resident);
        previousTimeScale = Time.timeScale;
        previousCursor = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        if (!EventSystem.current)
        {
            var events = new GameObject("Sugarford EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(trade.transform, false);
        }
        previousSelection = EventSystem.current.currentSelectedGameObject;
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowHud(null, null);
        modal.SetActive(true);
        SetPage(resident < 0 ? Page.Shop : Page.Resident);
    }

    public void Close()
    {
        modal.SetActive(false);
        OpenResident = -1;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursor;
        Cursor.visible = previousCursorVisible;
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(previousSelection && previousSelection.activeInHierarchy ? previousSelection : null);
    }

    void SetPage(Page page)
    {
        currentPage = page;
        shop.SetActive(page == Page.Shop);
        journal.SetActive(page == Page.Requests);
        residentPage.SetActive(page == Page.Resident);
        shopTab.gameObject.SetActive(OpenResident < 0);
        journalTab.gameObject.SetActive(OpenResident < 0);
        foreach (var tab in residentTabs) tab.gameObject.SetActive(page == Page.Resident);
        notice.text = "";
        Refresh();
        var initial = page == Page.Resident ? (bunAction.gameObject.activeSelf ? bunAction : requestAction.interactable ? requestAction :
            residentTrack.interactable ? residentTrack : residentTabs[0]) :
            page == Page.Shop ? shopTab : journalTab;
        initial.Select();
    }

    void SelectRequest(SugarfordTrade.Request request)
    {
        if (OpenResident < 0 || SugarfordTrade.Owner(request) != OpenResident) return;
        OpenRequest = request;
        notice.text = "";
        Refresh();
    }

    public void Refresh()
    {
        if (!modal.activeSelf) return;
        balance.text = trade.Tokens + (trade.Tokens == 1 ? " Sugar Token" : " Sugar Tokens");
        if (currentPage == Page.Shop)
        {
            title.text = "Sugarford Market";
            subtitle.text = trade.HasMarketPass ? "Market Pass active  ·  One token off every supply" : "Marlow  ·  Spend tokens earned from residents";
            for (int i = 0; i < ProductNames.Length; i++)
            {
                var product = (SugarfordTrade.Product)i;
                string block = trade.PurchaseBlock(product);
                int price = trade.Price(product);
                prices[i].text = product == SugarfordTrade.Product.MarketPass && trade.HasMarketPass ? "Owned" :
                    price == 1 ? "1 token" : price + " tokens";
                purchaseStates[i].text = block ?? "";
                buy[i].interactable = block == null;
            }
            NavigateList(buy);
            return;
        }

        if (currentPage == Page.Requests)
        {
            title.text = "Resident Requests";
            subtitle.text = "Track a request, then visit its resident to accept or turn it in.";
            for (int i = 0; i < requestDescriptions.Length; i++)
            {
                var request = (SugarfordTrade.Request)i;
                var state = trade.GetStatus(request);
                string repeatable = request == SugarfordTrade.Request.Lamps ? "  ·  Repeatable" : "";
                string detail = state == SugarfordTrade.Status.Locked ? trade.Objective(request) : $"{SugarfordTrade.Reward(request)} tokens{repeatable}";
                requestDescriptions[i].text = $"{SugarfordTrade.ResidentName(request)}  ·  {StatusText(state)}  ·  {detail}";
                track[i].interactable = trade.CanTrack(request);
                trackLabels[i].text = trade.Tracked == request ? "Untrack" : "Track";
            }
            NavigateList(track);
            return;
        }

        var current = OpenRequest;
        var status = trade.GetStatus(current);
        for (int i = 0; i < residentTabs.Length; i++)
        {
            var request = SugarfordTrade.ResidentRequest(OpenResident, i);
            residentTabLabels[i].text = SugarfordTrade.Title(request);
            residentTabs[i].GetComponent<Image>().color = request == current ? new Color(.42f, .51f, .31f) : new Color(.27f, .40f, .28f);
        }
        title.text = SugarfordTrade.ResidentName(current);
        subtitle.text = "Resident request  ·  " + StatusText(status);
        residentTitle.text = SugarfordTrade.Title(current);
        residentStory.text = status == SugarfordTrade.Status.Locked ? trade.Objective(current) : trade.Story(current);
        residentObjective.text = status == SugarfordTrade.Status.Locked ? "" : status == SugarfordTrade.Status.Available && current == SugarfordTrade.Request.Lamps
            ? "Next circuit: " + trade.CircuitName
            : status == SugarfordTrade.Status.Available ? "Accept to start this request." : trade.Objective(current);
        residentReward.text = status == SugarfordTrade.Status.Complete ? "Tokens collected" : $"Reward   {SugarfordTrade.Reward(current)} Sugar Tokens";
        requestAction.interactable = trade.CanActOn(current);
        actionLabel.text = status == SugarfordTrade.Status.Ready ? "Collect reward" :
            status == SugarfordTrade.Status.Available ? (requestAction.interactable ? "Accept request" : "Round paid") : StatusText(status);
        residentTrack.interactable = trade.CanTrack(current);
        residentTrackLabel.text = trade.Tracked == current ? "Untrack" : "Track";
        bool hasBun = trade.CanGiveBun(OpenResident);
        bunAction.gameObject.SetActive(hasBun);
        var primary = requestAction.interactable ? requestAction : residentTrack.interactable ? residentTrack : hasBun ? bunAction : closeButton;
        Link(residentTabs[0], right: residentTabs[1], down: primary);
        Link(residentTabs[1], left: residentTabs[0], down: hasBun ? bunAction : primary);
        Link(requestAction, up: residentTabs[0], right: residentTrack.interactable ? residentTrack : hasBun ? bunAction : closeButton, down: closeButton);
        Link(residentTrack, up: residentTabs[0], left: requestAction.interactable ? requestAction : null, right: hasBun ? bunAction : null, down: closeButton);
        Link(bunAction, up: residentTabs[1], left: residentTrack.interactable ? residentTrack : requestAction.interactable ? requestAction : null, down: closeButton);
        Link(closeButton, up: primary == closeButton ? residentTabs[0] : primary);
        RecoverSelection(primary);
    }

    void NavigateList(Button[] rows)
    {
        Button first = null, previous = null;
        foreach (var row in rows)
        {
            if (!row.interactable) continue;
            if (!first) first = row;
            if (previous) Link(previous, up: previous.navigation.selectOnUp, down: row);
            Link(row, up: previous ? previous : currentPage == Page.Shop ? shopTab : journalTab, down: closeButton);
            previous = row;
        }
        Link(shopTab, right: journalTab, down: first ? first : closeButton);
        Link(journalTab, left: shopTab, down: first ? first : closeButton);
        Link(closeButton, up: previous ? previous : currentPage == Page.Shop ? shopTab : journalTab);
        RecoverSelection(first ? first : closeButton);
    }

    static void Link(Button button, Selectable up = null, Selectable down = null, Selectable left = null, Selectable right = null)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right
        };
    }

    void RecoverSelection(Button fallback)
    {
        var system = EventSystem.current;
        if (system && system.currentSelectedGameObject && system.currentSelectedGameObject.transform.IsChildOf(window) &&
            system.currentSelectedGameObject.TryGetComponent<Selectable>(out var current) && (!current.IsActive() || !current.IsInteractable()))
            fallback.Select();
    }

    static string StatusText(SugarfordTrade.Status status)
    {
        switch (status)
        {
            case SugarfordTrade.Status.Available: return "Available";
            case SugarfordTrade.Status.Active: return "In progress";
            case SugarfordTrade.Status.Ready: return "Ready to turn in";
            case SugarfordTrade.Status.Locked: return "Locked";
            default: return "Complete";
        }
    }

    public void ShowNotice(string text) => notice.text = text;
    public void ShowHud(string interaction, string request)
    {
        SetHud(prompt, promptText, interaction);
        SetHud(tracker, trackerText, request);
    }

    static void SetHud(GameObject panel, Text label, string value)
    {
        bool active = !string.IsNullOrEmpty(value);
        if (panel.activeSelf != active) panel.SetActive(active);
        if (active && label.text != value) label.text = value;
    }

    GameObject MakePage(string name) =>
        Box(window, name, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1052, 676)).gameObject;

    static Canvas CreateCanvas(string name, Transform parent, int order, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        GameUITheme.Scale(canvas);
        if (raycast) go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var rect = GameUITheme.Rect(parent, name, anchor, size);
        rect.anchoredPosition = at;
        return rect;
    }

    static RectTransform Row(Transform parent, string name, float y, float height)
    {
        var row = Box(parent, name, new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(965, height));
        GameUITheme.Image(row, new Color(.13f, .22f, .16f));
        return row;
    }

    static Text Label(Transform parent, string name, string value, int size, Vector2 at, Vector2 bounds, Color color,
        bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var rect = Box(parent, name, new Vector2(.5f, .5f), at, bounds);
        if (alignment == TextAnchor.MiddleLeft) rect.pivot = new Vector2(0, .5f);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = SecondIslandBlackboards.InterfaceFont ? SecondIslandBlackboards.InterfaceFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    static Button Button(Transform parent, string name, string label, Vector2 at, Vector2 size, UnityEngine.Events.UnityAction action, out Text caption)
    {
        var rect = Box(parent, name, new Vector2(.5f, .5f), at, size);
        GameUITheme.Image(rect, new Color(.27f, .40f, .28f)).raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.highlightedColor = new Color(.97f, 1f, .8f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(.53f, .55f, .51f);
        button.colors = colors;
        button.onClick.AddListener(action);
        caption = Label(rect, "Button text", label, 21, Vector2.zero, size - new Vector2(12, 4), Paper, true, TextAnchor.MiddleCenter);
        return button;
    }

    static GameObject MakeHud(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size, int fontSize, out Text label)
    {
        var frame = Box(parent, name, anchor, at, size);
        GameUITheme.Image(frame, Wood);
        var face = Box(frame, "Slate", new Vector2(.5f, .5f), Vector2.zero, size - new Vector2(5, 5));
        GameUITheme.Image(face, Slate);
        label = Label(face, "Chalk text", "", fontSize, Vector2.zero, size - new Vector2(20, 10), Paper, false, TextAnchor.MiddleCenter);
        frame.gameObject.SetActive(false);
        return frame.gameObject;
    }
}
