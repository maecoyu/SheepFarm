using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// 상단 재화 바, 가이드 퀘스트 배너, 하단 4탭, 토스트 메시지, 가로/세로 전환
public class Hud : MonoBehaviour
{
    // UI가 차지하는 높이와 간격 (UI 단위)
    public const float TopBarHeight = 130f, Gap = 14f;
    const float RowHeight = 140f;
    /// 아래쪽 UI의 높이. 세로형은 퀘스트와 탭이 두 줄
    public static float BottomHeight => Game.I.Screen.Portrait ? RowHeight * 2f + Gap : RowHeight;

    public RectTransform GoldIcon { get; private set; }
    public RectTransform CrystalIcon { get; private set; }
    public RectTransform QuestIcon { get; private set; }
    public RectTransform BagIcon { get; private set; }

    ScreenLayout screen;
    GameState state;

    RectTransform topBar, tabBar, quest;
    // 목장 양옆의 작은 버튼. 왼쪽: 시간대·날씨, 벽에 붙은 배치 수정 / 오른쪽: 주문판·포토 모드
    const float SideWidth = 96f, SideHeight = 104f, TestHeight = 46f, EditWidth = 118f, EditHeight = 120f;
    RectTransform timeButton, weatherButton, testButton, editButton, orderButton, photoButton;
    GameObject orderBadge;
    Text orderCount;
    Image questPanel;
    Text levelText, goldText, crystalText, questText, questSub, toastText;
    UiBar expBar, questBar;
    Image toastPanel, gainPanel, gainIcon;
    Text gainText;
    readonly List<CanvasGroup> groups = new List<CanvasGroup>();
    readonly List<RectTransform> currency = new List<RectTransform>(); // 골드와 다이아. 세로형에서는 왼쪽으로 조금 옮김
    readonly List<float> currencyX = new List<float>();
    readonly RectTransform[] tabs = new RectTransform[4];

    const float SpendSeconds = 0.6f; // 골드를 쓴 뒤 숫자가 다 내려가기까지
    float shownGold, goldTarget, spendSpeed, goldPop, crystalPop, bagPop, toastTime, gainTime;

    static readonly Color QuestIdle = new Color(1f, 0.97f, 0.9f);
    static readonly Color QuestDone = new Color(0.62f, 0.9f, 0.5f);

    /// 월드 중심이 화면 중심보다 얼마나 위에 있어야 하는지 (위·아래 UI 높이 차이)
    public float PlayAreaOffset => (BottomHeight - TopBarHeight) / 2f;

    public void Init()
    {
        screen = Game.I.Screen;
        state = Game.I.State;
        shownGold = goldTarget = state.Gold;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        BuildTopBar();
        BuildQuest();
        BuildTabs();
        BuildSides();
        BuildToast();
        BuildGain();
        foreach (var part in new[] { topBar, quest, tabBar, timeButton, weatherButton, testButton, editButton, orderButton, photoButton }) groups.Add(part.gameObject.AddComponent<CanvasGroup>());

        screen.Changed += Layout;
        Layout();
    }

    // ---------------------------------------------------------------- 만들기

    void BuildTopBar()
    {
        var panel = Ui.Image("Top Bar", screen.Frame, "ui_panel", Art.Cream);
        topBar = panel.rectTransform;

        // 왼쪽: 레벨 + 경험치
        var left = new Vector2(0f, 0.5f);
        expBar = new UiBar("Exp Bar", topBar, new Color(0.55f, 0.82f, 0.95f));
        Ui.Place(expBar.Root, left, left, new Vector2(85f, 0f), new Vector2(195f, 44f));
        var star = Ui.Image("Level Badge", topBar, "icon_star", Color.white);
        Ui.Place(star.rectTransform, left, new Vector2(0.5f, 0.5f), new Vector2(68f, 0f), new Vector2(112f, 112f));
        levelText = Ui.Text("Level", star.transform, 38, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(levelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(80f, 50f));

        // 가운데: 골드 + 설탕 결정
        goldText = Currency("Gold", "coin", -190f, 235f, out var goldIcon);
        GoldIcon = goldIcon;
        crystalText = Currency("Crystal", "crystal", 85f, 195f, out var crystalIcon);
        CrystalIcon = crystalIcon;

        // 오른쪽: 화면 전환 + 인벤토리 + 메뉴
        TopButton("화면 전환", "icon_rotate", -246f, () => screen.SetPortrait(!screen.Portrait));
        BagIcon = TopButton("인벤토리", "icon_storage", -152f, () => Game.I.InventoryPage.Open());
        TopButton("메뉴", "icon_menu", -58f, () => ComingSoon("메뉴"));
    }

    Text Currency(string name, string icon, float x, float width, out RectTransform iconRect)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var pill = Ui.Image(name + " Pill", topBar, "ui_fill", new Color(0.95f, 0.87f, 0.76f));
        Ui.Place(pill.rectTransform, mid, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, 64f));
        var img = Ui.Image(name + " Icon", topBar, icon, Color.white);
        Ui.Place(img.rectTransform, mid, mid, new Vector2(x + 12f, 0f), new Vector2(78f, 78f));
        iconRect = img.rectTransform;
        var text = Ui.Text(name + " Text", topBar, 42, TextAnchor.MiddleRight, Art.Outline);
        Ui.Place(text.rectTransform, mid, new Vector2(1f, 0.5f), new Vector2(x + width - 18f, 0f), new Vector2(width - 74f, 60f));
        Ui.Fit(text, 22);
        foreach (var rt in new[] { pill.rectTransform, iconRect, text.rectTransform })
        {
            currency.Add(rt);
            currencyX.Add(rt.anchoredPosition.x);
        }
        return text;
    }

    RectTransform TopButton(string label, string icon, float x, System.Action onClick)
    {
        var img = Ui.Image(label, topBar, icon, Color.white);
        Ui.Place(img.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(84f, 84f));
        Ui.Clickable(img, onClick);
        return img.rectTransform;
    }

    void BuildQuest()
    {
        questPanel = Ui.Image("Quest Banner", screen.Frame, "ui_panel", QuestIdle);
        quest = questPanel.rectTransform;
        Ui.Clickable(questPanel, () => Game.I.OnQuestTapped());

        var left = new Vector2(0f, 0.5f);
        var icon = Ui.Image("Icon", quest, "crop_strawberry", Color.white);
        icon.preserveAspect = true;
        QuestIcon = icon.rectTransform;
        Ui.Place(QuestIcon, left, new Vector2(0.5f, 0.5f), new Vector2(75f, 0f), new Vector2(88f, 88f));
        questText = Ui.Text("Title", quest, 40, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(questText.rectTransform, left, left, new Vector2(140f, 24f), new Vector2(480f, 50f));
        questBar = new UiBar("Bar", quest, new Color(1f, 0.62f, 0.72f));
        questSub = Ui.Text("Sub", quest, 34, TextAnchor.MiddleRight, Art.Outline);
    }

    void BuildTabs()
    {
        var panel = Ui.Image("Tab Bar", screen.Frame, "ui_panel", Art.Cream);
        tabBar = panel.rectTransform;
        string[] names = { "상점", "양 관리", "강화 및 연구", "건설" };
        string[] icons = { "icon_shop", "sheep_icon", "icon_upgrade", "icon_build" };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            string label = names[i];
            var tab = Ui.Image("Tab " + label, tabBar, "ui_fill", new Color(1f, 1f, 1f, 0f));
            Ui.Clickable(tab, () => OnTab(index));
            tabs[i] = tab.rectTransform;
            var icon = Ui.Image("Icon", tab.transform, icons[i], Color.white);
            icon.preserveAspect = true;
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 17f), new Vector2(72f, 72f));
            var text = Ui.Text("Label", tab.transform, 30, TextAnchor.MiddleCenter, Art.Outline);
            text.text = label;
            Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(180f, 34f));
        }
    }

    void BuildSides()
    {
        timeButton = SideButton("시간대", "time_day", () => state.Sky.NextTime());
        weatherButton = SideButton("날씨", "weather_sunny", () => Toast($"{Game.I.WeatherNews()} {CropData.TimeText(state.Sky.SecondsLeft)} 뒤에 바뀌어요."));
        var test = Ui.TextButton("테스트", screen.Frame, new Color(0.9f, 0.86f, 1f), 24, () => state.Sky.NextWeather(), out _);
        test.name = "날씨 테스트";
        testButton = test.rectTransform;
        testButton.gameObject.SetActive(Game.I.Config.weatherTestButton);
        BuildEditButton();
        orderButton = SideButton("주문판", "icon_order", () => Game.I.OrderPage.Open());
        photoButton = SideButton("포토", "icon_camera", () => Game.I.Photo.Open());

        // 바로 납품할 수 있는 주문의 수
        var badge = Ui.Image("Badge", orderButton, "ui_fill", new Color(1f, 0.45f, 0.5f));
        Ui.Place(badge.rectTransform, new Vector2(0f, 1f), Ui.Center, new Vector2(10f, -10f), new Vector2(44f, 44f));
        orderCount = Ui.Text("Text", badge.transform, 30, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(orderCount.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(40f, 40f));
        orderBadge = badge.gameObject;
    }

    /// 왼쪽 벽에 붙은 [배치 수정]. 둥근 네모의 왼쪽을 화면 밖으로 밀고 잘라 내서 벽에서 튀어나온 것처럼 보임
    void BuildEditButton()
    {
        const float Hidden = 40f;
        editButton = Ui.Rect("Side Edit", screen.Frame);
        editButton.gameObject.AddComponent<RectMask2D>();
        var panel = Ui.Image("배치 수정", editButton, "ui_panel", new Color(0.78f, 0.9f, 1f));
        Ui.Place(panel.rectTransform, Vector2.zero, Vector2.zero, new Vector2(-Hidden, 0f), new Vector2(EditWidth + Hidden, EditHeight));
        Ui.Clickable(panel, () => Game.I.Farm.StartBuild(null));
        var picture = Ui.Image("Icon", editButton, "icon_move", Color.white);
        Ui.Place(picture.rectTransform, Ui.Center, Ui.Center, new Vector2(-4f, 16f), new Vector2(70f, 70f));
        var text = Ui.Text("Label", editButton, 26, TextAnchor.MiddleCenter, Art.Outline);
        text.text = "배치 수정";
        Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-4f, 10f), new Vector2(EditWidth, 30f));
    }

    RectTransform SideButton(string label, string icon, System.Action onClick)
    {
        var panel = Ui.Image("Side " + label, screen.Frame, "ui_panel", new Color(1f, 0.97f, 0.9f, 0.95f));
        Ui.Clickable(panel, onClick);
        var picture = Ui.Image("Icon", panel.transform, icon, Color.white);
        Ui.Place(picture.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 13f), new Vector2(62f, 62f));
        var text = Ui.Text("Label", panel.transform, 24, TextAnchor.MiddleCenter, Art.Outline);
        text.text = label;
        Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(SideWidth, 28f));
        return panel.rectTransform;
    }

    static void ShowSide(RectTransform button, string icon, string label)
    {
        button.Find("Icon").GetComponent<Image>().sprite = Art.Get(icon);
        SetText(button.Find("Label").GetComponent<Text>(), label);
    }

    void BuildToast()
    {
        toastPanel = Ui.Image("Toast", screen.Frame, "ui_fill", Art.Outline);
        toastText = Ui.Text("Text", toastPanel.transform, 38, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));
        toastPanel.gameObject.SetActive(false);
    }

    /// 인벤토리 버튼 아래에 잠깐 뜨는 "각설탕 +2"
    void BuildGain()
    {
        gainPanel = Ui.Image("Gain", topBar, "ui_fill", Art.Outline);
        var right = new Vector2(1f, 0f);
        Ui.Place(gainPanel.rectTransform, right, Vector2.one, new Vector2(-14f, -10f), new Vector2(330f, 64f));
        gainIcon = Ui.Image("Icon", gainPanel.transform, "item_sugar_cube", Color.white);
        gainIcon.preserveAspect = true;
        Ui.Place(gainIcon.rectTransform, new Vector2(0f, 0.5f), Ui.Center, new Vector2(42f, 0f), new Vector2(50f, 50f));
        gainText = Ui.Text("Text", gainPanel.transform, 32, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(gainText.rectTransform, Ui.Center, Ui.Center, new Vector2(26f, 0f), new Vector2(240f, 40f));
        gainPanel.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 배치 (화면 크기가 바뀔 때마다 호출)

    void Layout()
    {
        float width = screen.Size.x - Gap * 2f;
        var top = new Vector2(0.5f, 1f);

        Ui.Place(topBar, top, top, new Vector2(0f, -Gap), new Vector2(width, TopBarHeight));

        // 세로형은 좁으므로 경험치 막대를 줄이고 재화를 왼쪽으로
        bool portrait = screen.Portrait;
        expBar.Root.sizeDelta = new Vector2(portrait ? 140f : 195f, 44f);
        for (int i = 0; i < currency.Count; i++)
            currency[i].anchoredPosition = new Vector2(currencyX[i] - (portrait ? 72f : 0f), 0f);

        // 가로형: 퀘스트(왼쪽) + 탭(오른쪽)을 한 줄에 놓아 목장 시야 확보 / 세로형: 퀘스트가 탭 위에
        float questWidth = portrait ? width : width * 0.42f;
        Ui.Place(quest, Vector2.zero, Vector2.zero, new Vector2(Gap, portrait ? RowHeight + Gap * 2f : Gap), new Vector2(questWidth, RowHeight));
        Ui.Place(tabBar, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Gap, Gap), new Vector2(portrait ? width : width - questWidth - Gap, RowHeight));

        float tabWidth = (tabBar.sizeDelta.x - 24f) / tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
            Ui.Place(tabs[i], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f + tabWidth * i, 0f), new Vector2(tabWidth, RowHeight - 22f));

        float barWidth = questWidth - 140f - 215f;
        Ui.Place(questBar.Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(140f, -26f), new Vector2(barWidth, 30f));
        Ui.Place(questSub.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, -24f), new Vector2(180f, 44f));

        // 양옆 버튼. 오른쪽은 인벤토리 알림(각설탕 +2)이 뜨는 자리를 비워 둠
        Vector2 leftTop = new Vector2(0f, 1f), rightTop = Vector2.one, side = new Vector2(SideWidth, SideHeight);
        float y = -TopBarHeight - Gap * 2f;
        Ui.Place(timeButton, leftTop, leftTop, new Vector2(Gap, y), side);
        Ui.Place(weatherButton, leftTop, leftTop, new Vector2(Gap, y - SideHeight - 8f), side);
        Ui.Place(testButton, leftTop, leftTop, new Vector2(Gap, y - SideHeight * 2f - 14f), new Vector2(SideWidth, TestHeight));
        Ui.Place(editButton, leftTop, leftTop, new Vector2(0f, y - SideHeight * 2f - TestHeight - 28f), new Vector2(EditWidth, EditHeight));
        y -= 72f;
        Ui.Place(orderButton, rightTop, rightTop, new Vector2(-Gap, y), side);
        Ui.Place(photoButton, rightTop, rightTop, new Vector2(-Gap, y - SideHeight - 8f), side);

        Ui.Place(toastPanel.rectTransform, top, top, new Vector2(0f, -TopBarHeight - 40f), new Vector2(860f, 84f));
    }

    // ---------------------------------------------------------------- 동작

    /// 이 화면 좌표가 상단 바·배너·탭 위인지
    public bool Blocks(Vector2 pixel)
        => !screen.InFrame(pixel) || Ui.Contains(topBar, pixel) || Ui.Contains(quest, pixel)
           || Ui.Contains(tabBar, pixel) || Ui.Contains(timeButton, pixel) || Ui.Contains(weatherButton, pixel)
           || Ui.Contains(testButton, pixel) || Ui.Contains(editButton, pixel) || Ui.Contains(orderButton, pixel) || Ui.Contains(photoButton, pixel);

    /// 배치 화면에서는 퀘스트와 탭, 양옆 버튼을 숨기고 그 자리에 설치 띠를 보여 줌
    public void ShowBottom(bool show)
    {
        quest.gameObject.SetActive(show);
        tabBar.gameObject.SetActive(show);
        foreach (var button in new[] { timeButton, weatherButton, editButton, orderButton, photoButton }) button.gameObject.SetActive(show);
        testButton.gameObject.SetActive(show && Game.I.Config.weatherTestButton);
    }

    void OnTab(int index)
    {
        if (index == 0) Game.I.Shop.Open();
        else if (index == 1) Game.I.SheepPage.Open();
        else if (index == 2) Game.I.TreePage.Open();
        else Game.I.BuildShop.Open();
    }

    public void Toast(string message)
    {
        toastText.text = message;
        toastTime = 2f;
        toastPanel.gameObject.SetActive(true);
        toastPanel.rectTransform.SetAsLastSibling(); // 건설·상점 화면 위에도 보이도록
        PlaceToast();
    }

    /// 큰 창에서는 탭과 내용을 가리지 않도록 맨 위 제목 줄에
    void PlaceToast() => toastPanel.rectTransform.anchoredPosition = new Vector2(0f, Game.I.PageOpen ? -28f : -TopBarHeight - 40f);

    public void ComingSoon(string label) => Toast($"'{label}' 기능은 준비 중이에요!");

    public void PopGold() => goldPop = 1f;
    public void PopCrystal() => crystalPop = 1f;
    public void PopBag() => bagPop = 1f;

    public void ShowGain(string sprite, string text)
    {
        gainIcon.sprite = Art.Get(sprite);
        gainText.text = text;
        gainTime = 1.4f;
        gainPanel.gameObject.SetActive(true);
    }

    void Update()
    {
        // 공방 화면은 목장이 비치므로 HUD를 숨김
        float shown = Game.I.WorkshopPage.IsOpen ? 0f : 1f;
        foreach (var group in groups) group.alpha = shown;

        // 골드 숫자가 촤르륵 올라가는 느낌
        if (goldTarget != state.Gold)
        {
            // 얼마를 쓰든 같은 시간 안에 촤르륵 내려가도록 금액에 맞춰 속도를 정함
            goldTarget = state.Gold;
            spendSpeed = (shownGold - goldTarget) / SpendSeconds;
        }
        float speed = shownGold > goldTarget ? spendSpeed : Mathf.Max(30f, (goldTarget - shownGold) * 10f);
        shownGold = Mathf.MoveTowards(shownGold, goldTarget, speed * Time.deltaTime);
        SetText(goldText, Mathf.RoundToInt(shownGold).ToString("N0"));
        SetText(crystalText, state.Crystal.ToString("N0"));
        SetText(levelText, state.Level.ToString());
        expBar.Set(state.Exp / (float)state.ExpToNext);

        goldPop = Pop(GoldIcon, goldPop);
        crystalPop = Pop(CrystalIcon, crystalPop);
        bagPop = Pop(BagIcon, bagPop);
        if (gainTime > 0f)
        {
            gainTime -= Time.deltaTime;
            float alpha = Mathf.Clamp01(gainTime * 3f);
            var back = Art.Outline; back.a = alpha * 0.9f;
            gainPanel.color = back;
            gainIcon.color = gainText.color = new Color(1f, 1f, 1f, alpha);
            if (gainTime <= 0f) gainPanel.gameObject.SetActive(false);
        }

        UpdateQuest();
        var time = Game.I.Config.DayTimeOf(state.Sky.Time);
        ShowSide(timeButton, time.icon, time.name);
        var weather = Game.I.Config.WeatherOf(state.Sky.Weather);
        ShowSide(weatherButton, weather.icon, weather.name);
        int ready = state.Orders.ReadyCount;
        orderBadge.SetActive(ready > 0);
        SetText(orderCount, ready.ToString());

        if (toastTime > 0f)
        {
            toastTime -= Time.deltaTime;
            float alpha = Mathf.Clamp01(toastTime * 3f);
            var color = Art.Outline; color.a = alpha * 0.92f;
            toastPanel.color = color;
            toastText.color = new Color(1f, 1f, 1f, alpha);
            float enter = Mathf.Clamp01((2f - toastTime) * 6f);
            toastPanel.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Ease.OutBack(enter));
            PlaceToast(); // 알림이 떠 있는 동안 창이 열리거나 화면이 돌아갈 수 있음
            if (toastTime <= 0f) toastPanel.gameObject.SetActive(false);
        }
    }

    void UpdateQuest()
    {
        var q = state.Quest;
        SetText(questText, q.Title);
        SetText(questSub, q.Done ? "보상 받기!" : $"{q.Progress}/{q.Target}");
        questBar.Set(q.Progress / (float)q.Target);
        var icon = QuestIcon.GetComponent<Image>();
        icon.sprite = Art.Get(q.Icon);

        if (q.Done)
        {
            float pulse = (Mathf.Sin(Time.time * 7f) + 1f) / 2f;
            questPanel.color = Color.Lerp(QuestDone, new Color(0.85f, 1f, 0.75f), pulse);
            quest.localScale = Vector3.one * (1f + 0.015f * pulse);
        }
        else
        {
            questPanel.color = QuestIdle;
            quest.localScale = Vector3.one;
        }
    }

    static float Pop(RectTransform rt, float pop)
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 5f);
        rt.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI));
        return pop;
    }

    static void SetText(Text text, string value)
    {
        if (text.text != value) text.text = value;
    }
}
