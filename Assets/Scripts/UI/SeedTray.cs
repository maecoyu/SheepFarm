using UnityEngine;
using UnityEngine.UI;

/// 씨앗 선택창. 빈 밭에 심을 때와, 자라는 밭의 작물을 바꿀 때 같이 씁니다.
/// 카드를 누르면 고른 밭에 심고, 카드를 밭으로 끌고 가면 훑은 밭마다 심습니다.
public class SeedTray : MonoBehaviour
{
    const int Columns = 4;
    const float Width = 850f, CardWidth = 200f, CardHeight = 226f, Header = 84f, Padding = 25f;

    class Card
    {
        public CropData crop;
        public Image panel, icon, padlock;
        public Text info;
    }

    public bool IsOpen => root.gameObject.activeSelf;
    /// 지금 심으려고 고른 밭 (노랗게 표시됨)
    public Field Target { get; private set; }
    /// 마지막으로 고른 작물. 창이 열려 있는 동안 다른 빈 밭을 훑으면 이 작물이 심어짐
    public CropData Selected { get; private set; }

    RectTransform root;
    Text title;
    Card[] cards;
    Image ghost;
    bool changing;

    public void Init()
    {
        var game = Game.I;
        var crops = game.Config.crops;
        int rows = Mathf.Max(1, Mathf.CeilToInt(crops.Length / (float)Columns));

        var panel = Ui.Image("Seed Tray", game.Screen.Frame, "ui_panel", Art.Cream);
        panel.raycastTarget = true;
        root = panel.rectTransform;
        void Layout() => Ui.Place(root, Vector2.zero, Vector2.zero, new Vector2(Hud.Gap, Hud.BottomHeight + Hud.Gap * 2f),
            new Vector2(Width, Header + rows * (CardHeight + 8f) + 18f));
        Layout();
        game.Screen.Changed += Layout;

        var topLeft = new Vector2(0f, 1f);
        title = Ui.Text("Title", root, 40, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(title.rectTransform, topLeft, new Vector2(0f, 0.5f), new Vector2(34f, -46f), new Vector2(700f, 50f));

        cards = new Card[crops.Length];
        for (int i = 0; i < crops.Length; i++)
        {
            var spot = new Vector2(Padding + i % Columns * CardWidth, -Header - i / Columns * (CardHeight + 8f));
            cards[i] = BuildCard(crops[i], spot);
        }
        Ui.CloseButton(root, Close);

        ghost = Ui.Image("Dragged Seed", game.Screen.Frame, "sprout", Color.white);
        ghost.preserveAspect = true;
        ghost.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
    }

    Card BuildCard(CropData crop, Vector2 position)
    {
        var card = new Card { crop = crop };
        var topLeft = new Vector2(0f, 1f);
        var top = new Vector2(0.5f, 1f);
        card.panel = Ui.Image("Seed " + crop.name, root, "ui_panel", Color.white);
        Ui.Place(card.panel.rectTransform, topLeft, topLeft, position, new Vector2(CardWidth - 8f, CardHeight));
        Ui.Clickable(card.panel, () => OnCard(crop));

        card.icon = Ui.Image("Icon", card.panel.transform, crop.sprite, Color.white);
        card.icon.preserveAspect = true;
        Ui.Place(card.icon.rectTransform, top, Ui.Center, new Vector2(0f, -70f), new Vector2(104f, 104f));
        card.padlock = Ui.Image("Lock", card.panel.transform, "icon_lock", Color.white);
        Ui.Place(card.padlock.rectTransform, top, Ui.Center, new Vector2(0f, -70f), new Vector2(76f, 76f));

        var name = Ui.Text("Name", card.panel.transform, 34, TextAnchor.MiddleCenter, Art.Outline);
        name.text = crop.name;
        Ui.Place(name.rectTransform, top, Ui.Center, new Vector2(0f, -144f), new Vector2(180f, 40f));
        card.info = Ui.Text("Info", card.panel.transform, 28, TextAnchor.MiddleCenter, new Color(0.55f, 0.4f, 0.3f));
        Ui.Place(card.info.rectTransform, top, Ui.Center, new Vector2(0f, -186f), new Vector2(180f, 36f));
        return card;
    }

    bool Unlocked(CropData crop) => Game.I.State.Level >= crop.unlockLevel;

    // ---------------------------------------------------------------- 열고 닫기

    public void OpenPlant(Field field) => Open(field, false);
    public void OpenChange(Field field) => Open(field, true);

    void Open(Field field, bool change)
    {
        Game.I.Info.Close();
        changing = change;
        Selected = null;
        Target = field;
        title.text = change ? "어떤 작물로 바꿀까요?" : "어떤 작물을 심을까요?";
        root.gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        root.gameObject.SetActive(false);
        ghost.gameObject.SetActive(false);
        Target = null;
        Selected = null;
    }

    public void Retarget(Field field) => Target = field;

    public void Refresh()
    {
        foreach (var card in cards)
        {
            bool open = Unlocked(card.crop);
            card.panel.color = !open ? new Color(0.86f, 0.83f, 0.79f) : card.crop == Selected ? new Color(1f, 0.9f, 0.55f) : Color.white;
            card.icon.color = open ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            card.padlock.enabled = !open;
            card.info.text = open ? $"{CropData.TimeText(card.crop.growSeconds)} / 밥 {card.crop.food:0}" : $"레벨 {card.crop.unlockLevel} 필요";
        }
    }

    // ---------------------------------------------------------------- 심기

    void OnCard(CropData crop)
    {
        if (!Unlocked(crop))
        {
            Game.I.Hud.Toast($"'{crop.name}'은(는) 레벨 {crop.unlockLevel}이 되면 심을 수 있어요!");
            return;
        }
        Selected = crop;
        if (Target != null) Target.Plant(crop);
        Refresh();
        FinishPlanting();
    }

    /// 이 밭에 고른 작물을 심음. 새로 심는 중에는 자라고 있는 밭을 건드리지 않음
    public void Paint(Field field, CropData crop)
    {
        if (!changing && field.State != FieldState.Empty) return;
        field.Plant(crop);
    }

    /// 한 번의 심기 동작이 끝났을 때: 더 심을 곳이 있으면 창을 열어 두고, 없으면 닫음
    public void FinishPlanting()
    {
        var empty = Game.I.Farm.Fields.Find(f => f.State == FieldState.Empty);
        if (changing || empty == null) { Close(); return; }
        if (Target == null || Target.State != FieldState.Empty) Target = empty;
    }

    // ---------------------------------------------------------------- 입력 처리용

    public bool Over(Vector2 pixel) => Ui.Contains(root, pixel);

    /// 이 위치에 있는 (심을 수 있는) 작물 카드
    public CropData CropAt(Vector2 pixel)
    {
        foreach (var card in cards)
            if (Unlocked(card.crop) && Ui.Contains(card.panel.rectTransform, pixel)) return card.crop;
        return null;
    }

    /// 손가락을 따라다니는 씨앗 그림
    public void ShowGhost(CropData crop, Vector2 world)
    {
        ghost.gameObject.SetActive(crop != null);
        if (crop == null) return;
        ghost.sprite = Art.Get(crop.sprite);
        Ui.Place(ghost.rectTransform, Ui.Center, Ui.Center, Game.I.Screen.WorldToUi(world) + new Vector2(0f, 60f), new Vector2(110f, 110f));
    }
}
