using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// 상단 재화 바, 가이드 퀘스트 배너, 하단 5탭, 토스트 메시지
public class Hud : MonoBehaviour
{
    // UI가 차지하는 높이와 간격 (UI 단위)
    public const float TopBarHeight = 130f, Gap = 14f, BottomHeight = 140f;

    public RectTransform GoldIcon { get; private set; }
    public RectTransform CrystalIcon { get; private set; }
    public RectTransform QuestIcon { get; private set; }

    ScreenLayout screen;
    GameState state;

    RectTransform topBar, tabBar, quest;
    Image questPanel;
    Text levelText, goldText, crystalText, questText, questSub, toastText;
    UiBar expBar, questBar;
    Image toastPanel;
    readonly RectTransform[] tabs = new RectTransform[5];
    public const int HomeTab = 2;

    float shownGold, goldPop, crystalPop, toastTime;

    static readonly Color QuestIdle = new Color(1f, 0.97f, 0.9f);
    static readonly Color QuestDone = new Color(0.62f, 0.9f, 0.5f);

    /// 월드 중심이 화면 중심보다 얼마나 위에 있어야 하는지 (위·아래 UI 높이 차이)
    public float PlayAreaOffset => (BottomHeight - TopBarHeight) / 2f;

    public void Init()
    {
        screen = Game.I.Screen;
        state = Game.I.State;
        shownGold = state.Gold;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        BuildTopBar();
        BuildQuest();
        BuildTabs();
        BuildToast();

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
        crystalText = Currency("Crystal", "crystal", 85f, 155f, out var crystalIcon);
        CrystalIcon = crystalIcon;

        // 오른쪽: 창고 + 메뉴
        TopButton("창고", "icon_storage", -152f);
        TopButton("메뉴", "icon_menu", -58f);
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
        Ui.Place(text.rectTransform, mid, new Vector2(1f, 0.5f), new Vector2(x + width - 18f, 0f), new Vector2(width - 60f, 60f));
        return text;
    }

    void TopButton(string label, string icon, float x)
    {
        var img = Ui.Image(label, topBar, icon, Color.white);
        Ui.Place(img.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(84f, 84f));
        Ui.Clickable(img, () => ComingSoon(label));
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
        string[] names = { "상점", "도감", "목장", "강화/연구", "건설/배치" };
        string[] icons = { "icon_shop", "icon_book", "icon_home", "icon_upgrade", "icon_build" };
        for (int i = 0; i < 5; i++)
        {
            int index = i;
            string label = names[i];
            var tab = Ui.Image("Tab " + label, tabBar, "ui_fill", new Color(1f, 1f, 1f, 0f));
            Ui.Clickable(tab, () => OnTab(index));
            tabs[i] = tab.rectTransform;
            var icon = Ui.Image("Icon", tab.transform, icons[i], Color.white);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 17f), new Vector2(72f, 72f));
            var text = Ui.Text("Label", tab.transform, 30, TextAnchor.MiddleCenter, Art.Outline);
            text.text = label;
            Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(180f, 34f));
        }
    }

    void BuildToast()
    {
        toastPanel = Ui.Image("Toast", screen.Frame, "ui_fill", Art.Outline);
        toastText = Ui.Text("Text", toastPanel.transform, 38, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));
        toastPanel.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 배치 (화면 크기가 바뀔 때마다 호출)

    void Layout()
    {
        float width = screen.Size.x - Gap * 2f;
        var top = new Vector2(0.5f, 1f);

        Ui.Place(topBar, top, top, new Vector2(0f, -Gap), new Vector2(width, TopBarHeight));

        // 퀘스트(왼쪽) + 탭(오른쪽)을 한 줄에 놓아 목장 시야 확보
        float questWidth = width * 0.42f;
        Ui.Place(quest, Vector2.zero, Vector2.zero, new Vector2(Gap, Gap), new Vector2(questWidth, BottomHeight));
        Ui.Place(tabBar, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Gap, Gap), new Vector2(width - questWidth - Gap, BottomHeight));

        float tabWidth = (tabBar.sizeDelta.x - 24f) / 5f;
        for (int i = 0; i < 5; i++)
            Ui.Place(tabs[i], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f + tabWidth * i, 0f), new Vector2(tabWidth, BottomHeight - 22f));

        float barWidth = questWidth - 140f - 215f;
        Ui.Place(questBar.Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(140f, -26f), new Vector2(barWidth, 30f));
        Ui.Place(questSub.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, -24f), new Vector2(180f, 44f));

        Ui.Place(toastPanel.rectTransform, top, top, new Vector2(0f, -TopBarHeight - 40f), new Vector2(860f, 84f));
    }

    // ---------------------------------------------------------------- 동작

    /// 이 화면 좌표가 상단 바·배너·탭 위인지
    public bool Blocks(Vector2 pixel)
        => !screen.InFrame(pixel) || Ui.Contains(topBar, pixel) || Ui.Contains(quest, pixel)
           || Ui.Contains(tabBar, pixel);

    /// 지금 있는 화면의 탭을 분홍색으로
    public void SelectTab(int index)
    {
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].GetComponent<Image>().color = i == index ? new Color(1f, 0.8f, 0.86f) : new Color(1f, 1f, 1f, 0f);
    }

    /// 배치 화면에서는 퀘스트와 탭을 숨기고 그 자리에 설치 띠를 보여 줌
    public void ShowBottom(bool show)
    {
        quest.gameObject.SetActive(show);
        tabBar.gameObject.SetActive(show);
    }

    void OnTab(int index)
    {
        string[] names = { "상점", "도감", "목장", "강화/연구", "건설/배치" };
        if (index == 0) Game.I.Shop.Open();
        else if (index == HomeTab) Game.I.Farm.Recenter();
        else if (index == 4) Game.I.BuildShop.Open();
        else ComingSoon(names[index]);
    }

    public void Toast(string message)
    {
        toastText.text = message;
        toastTime = 2f;
        toastPanel.gameObject.SetActive(true);
        toastPanel.rectTransform.SetAsLastSibling(); // 건설·상점 화면 위에도 보이도록
        // 건설 화면에서는 위쪽 탭을 가리지 않도록 조금 아래에
        toastPanel.rectTransform.anchoredPosition = new Vector2(0f, Game.I.BuildShop.IsOpen ? -250f : -TopBarHeight - 40f);
    }

    public void ComingSoon(string label) => Toast($"'{label}' 기능은 준비 중이에요!");

    public void PopGold() => goldPop = 1f;
    public void PopCrystal() => crystalPop = 1f;

    void Update()
    {
        // 골드 숫자가 촤르륵 올라가는 느낌
        shownGold = Mathf.MoveTowards(shownGold, state.Gold, Mathf.Max(30f, (state.Gold - shownGold) * 10f) * Time.deltaTime);
        SetText(goldText, Mathf.RoundToInt(shownGold).ToString("N0"));
        SetText(crystalText, state.Crystal.ToString("N0"));
        SetText(levelText, state.Level.ToString());
        expBar.Set(state.Exp / (float)state.ExpToNext);

        goldPop = Pop(GoldIcon, goldPop);
        crystalPop = Pop(CrystalIcon, crystalPop);

        UpdateQuest();

        if (toastTime > 0f)
        {
            toastTime -= Time.deltaTime;
            float alpha = Mathf.Clamp01(toastTime * 3f);
            var color = Art.Outline; color.a = alpha * 0.92f;
            toastPanel.color = color;
            toastText.color = new Color(1f, 1f, 1f, alpha);
            float enter = Mathf.Clamp01((2f - toastTime) * 6f);
            toastPanel.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Ease.OutBack(enter));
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
