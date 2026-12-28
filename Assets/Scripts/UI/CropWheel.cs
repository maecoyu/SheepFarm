using UnityEngine;
using UnityEngine.UI;

/// 빈 밭을 누르면 밭 둘레에 반원으로 펼쳐지는 작물 버튼들.
/// 버튼을 톡 누르면 그 밭에 심고, 누른 채로 끌면 지나간 밭마다 차례로 심습니다.
/// (누르기·끌기 판정은 PointerController가 합니다)
public class CropWheel : MonoBehaviour
{
    const float ButtonSize = 138f;

    class Button
    {
        public CropData crop;
        public RectTransform root;
        public Image back, icon, padlock;
        public Text label;
    }

    /// 지금 작물을 고르고 있는 밭 (밝게 표시됨)
    public Field Target { get; private set; }
    public bool IsOpen => Target != null;

    RectTransform root;
    Button[] buttons;
    Image ghost;
    bool changing, dragging;
    float openTime;
    int combo;

    public void Init()
    {
        root = Ui.Rect("Crop Wheel", Game.I.Screen.Frame);
        Ui.Place(root, Ui.Center, Ui.Center, Vector2.zero, Vector2.zero);

        var crops = Game.I.Config.crops;
        buttons = new Button[crops.Length];
        for (int i = 0; i < crops.Length; i++) buttons[i] = Build(crops[i]);

        ghost = Ui.Image("Dragged Seed", Game.I.Screen.Frame, "sprout", Color.white);
        ghost.preserveAspect = true;
        ghost.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
    }

    Button Build(CropData crop)
    {
        var button = new Button { crop = crop };
        button.back = Ui.Image("Crop " + crop.name, root, "round_button", Color.white);
        button.root = button.back.rectTransform;
        button.icon = Ui.Image("Icon", button.root, crop.sprite, Color.white);
        button.icon.preserveAspect = true;
        Ui.Place(button.icon.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 4f), new Vector2(88f, 88f));
        button.padlock = Ui.Image("Lock", button.root, "icon_lock", Color.white);
        Ui.Place(button.padlock.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 4f), new Vector2(66f, 66f));
        var tag = Ui.Image("Tag", button.root, "ui_fill", Art.Outline);
        Ui.Place(tag.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 4f), new Vector2(118f, 38f));
        button.label = Ui.Text("Label", tag.transform, 26, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(button.label.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(118f, 34f));
        return button;
    }

    static bool Unlocked(CropData crop) => Game.I.State.Level >= crop.unlockLevel;

    // ---------------------------------------------------------------- 열고 닫기

    public void OpenPlant(Field field) => Open(field, false);
    public void OpenChange(Field field) => Open(field, true);

    void Open(Field field, bool change)
    {
        Game.I.Info.Close();
        Target = field;
        changing = change;
        dragging = false;
        openTime = 0f;
        root.gameObject.SetActive(true);
        Draw();
    }

    public void Close()
    {
        Target = null;
        dragging = false;
        root.gameObject.SetActive(false);
        ghost.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen) return;
        openTime += Time.deltaTime;
        Draw();
    }

    void Draw()
    {
        // 밭 위쪽 반원. 위에 자리가 없으면 아래쪽 반원으로
        var screen = Game.I.Screen;
        var center = screen.WorldToUi(Target.transform.position);
        float radiusX = Mathf.Max(215f, buttons.Length * 58f), radiusY = 190f, margin = ButtonSize / 2f + 16f;
        bool below = center.y + radiusY + margin > screen.Size.y / 2f - Hud.TopBarHeight - Hud.Gap;
        float limitX = Mathf.Max(0f, screen.Size.x / 2f - radiusX - margin);
        center.x = Mathf.Clamp(center.x, -limitX, limitX);

        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            float spread = buttons.Length == 1 ? 0.5f : i / (buttons.Length - 1f);
            float angle = Mathf.Lerp(170f, 10f, spread) * Mathf.Deg2Rad;
            var way = new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY * (below ? -1f : 1f));
            // 밭 가운데에서 하나씩 톡톡 튀어나옴
            float t = Mathf.Clamp01(openTime * 6f - i * 0.25f);
            float grow = t <= 0f ? 0f : Ease.OutBack(t);
            Ui.Place(button.root, Ui.Center, Ui.Center, center + way * grow, new Vector2(ButtonSize, ButtonSize));
            button.root.localScale = Vector3.one * grow;

            bool open = Unlocked(button.crop);
            button.back.color = open ? Art.Cream : new Color(0.82f, 0.79f, 0.75f);
            button.icon.color = open ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            button.padlock.enabled = !open;
            button.label.text = open ? CropData.TimeText(button.crop.growSeconds) : $"레벨 {button.crop.unlockLevel}";
        }
    }

    // ---------------------------------------------------------------- 입력 (PointerController가 부름)

    /// 이 위치에 있는 작물. 없으면 null
    public CropData CropAt(Vector2 pixel)
    {
        if (!IsOpen || dragging) return null;
        foreach (var button in buttons)
            if (Ui.Contains(button.root, pixel)) return button.crop;
        return null;
    }

    /// 잠긴 작물이면 안내하고 false
    public bool CheckUnlocked(CropData crop)
    {
        if (Unlocked(crop)) return true;
        Game.I.Hud.Toast($"{Josa.Add(crop.name, "은", "는")} 레벨 {crop.unlockLevel}이 되면 심을 수 있어요!");
        return false;
    }

    /// 톡 눌렀을 때: 고른 밭 한 칸에 심기
    public void PlantTarget(CropData crop)
    {
        Target.Plant(crop);
        Close();
    }

    /// 끄는 동안: 버튼은 숨기고 씨앗이 손가락을 따라다님
    public void Drag(CropData crop, Vector2 world)
    {
        if (!dragging)
        {
            dragging = true;
            combo = 0;
            root.gameObject.SetActive(false);
            ghost.sprite = Art.Get(crop.sprite);
            ghost.gameObject.SetActive(true);
        }
        Ui.Place(ghost.rectTransform, Ui.Center, Ui.Center, Game.I.Screen.WorldToUi(world) + new Vector2(0f, 60f), new Vector2(110f, 110f));
    }

    /// 지나간 밭에 심기. 새로 심는 중에는 이미 자라는 밭을 건드리지 않음
    public bool Paint(Field field, CropData crop)
    {
        if (!changing && field.State != FieldState.Empty) return false;
        if (!field.Plant(crop, 0.75f + Mathf.Min(combo, 12) * 0.05f)) return false;
        combo++;
        return true;
    }

    /// 손을 뗐을 때: 심었으면 닫고, 한 칸도 못 심었으면 다시 펼침
    public void Drop(bool planted)
    {
        if (planted) { Close(); return; }
        dragging = false;
        ghost.gameObject.SetActive(false);
        root.gameObject.SetActive(true);
        openTime = 0f;
        Draw();
    }
}
