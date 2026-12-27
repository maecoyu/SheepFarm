using UnityEngine;
using UnityEngine.UI;

/// 배치 화면의 아래쪽 띠: 고른 상품과 가격, [취소] [설치]. 옮기기만 할 때는 [완료]
public class BuildBar : MonoBehaviour
{
    RectTransform root;
    Image picture, install;
    Text titleText, helpText, leaveText;

    public void Init()
    {
        var panel = Ui.Image("Build Bar", Game.I.Screen.Frame, "ui_panel", Art.Cream);
        panel.raycastTarget = true;
        root = panel.rectTransform;
        Layout();
        Game.I.Screen.Changed += Layout;

        var left = new Vector2(0f, 0.5f);
        picture = Ui.Image("Picture", root, "field_soil", Color.white);
        picture.preserveAspect = true;
        Ui.Place(picture.rectTransform, left, Ui.Center, new Vector2(110f, 0f), new Vector2(150f, 124f));
        titleText = Ui.Text("Title", root, 42, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(titleText.rectTransform, left, left, new Vector2(210f, 28f), new Vector2(560f, 50f));
        helpText = Ui.Text("Help", root, 30, TextAnchor.MiddleLeft, new Color(0.55f, 0.4f, 0.3f));
        helpText.horizontalOverflow = HorizontalWrapMode.Wrap; // 세로형에서는 두 줄로
        LayoutText();

        var right = new Vector2(1f, 0.5f);
        install = Ui.TextButton("설치", root, Color.white, 42, () => Game.I.Farm.Install(), out _);
        Ui.Place(install.rectTransform, right, right, new Vector2(-20f, 0f), new Vector2(200f, 112f));
        var leave = Ui.TextButton("취소", root, new Color(1f, 0.8f, 0.86f), 42, () => Game.I.Farm.LeaveBuild(), out leaveText);
        Ui.Place(leave.rectTransform, right, right, new Vector2(-236f, 0f), new Vector2(170f, 112f));
        root.gameObject.SetActive(false);
    }

    void Layout()
    {
        var bottom = new Vector2(0.5f, 0f);
        bool portrait = Game.I.Screen.Portrait;
        Ui.Place(root, bottom, bottom, new Vector2(0f, Hud.Gap), new Vector2(Mathf.Min(1240f, Game.I.Screen.Size.x - Hud.Gap * 2f), portrait ? 190f : 160f));
        if (helpText != null) LayoutText();
    }

    void LayoutText()
    {
        var left = new Vector2(0f, 0.5f);
        titleText.rectTransform.anchoredPosition = new Vector2(210f, Game.I.Screen.Portrait ? 44f : 28f);
        Ui.Place(helpText.rectTransform, left, left, new Vector2(210f, -30f), new Vector2(root.sizeDelta.x - 640f, 84f));
    }

    public void Show(bool show)
    {
        root.gameObject.SetActive(show);
        if (show) Update();
    }

    public bool Over(Vector2 pixel) => Ui.Contains(root, pixel);

    void Update()
    {
        if (!root.gameObject.activeSelf) return;
        var farm = Game.I.Farm;
        var product = farm.Product;
        install.gameObject.SetActive(product != null);
        leaveText.text = product != null && !farm.PlacedAny ? "취소" : "완료";
        if (product == null)
        {
            picture.sprite = Art.Get("icon_build");
            titleText.text = "배치 옮기기";
            helpText.text = "경작지나 구조물을 끌어서 옮겨 주세요";
            return;
        }
        picture.sprite = Art.Get(product.sprite);
        titleText.text = $"{product.name}   {Mathf.Max(0, farm.NextPrice(product)):N0} 골드";
        helpText.text = product.play != PlayKind.None ? $"양이 놀고 나면 {CropData.TimeText(product.happySeconds)} 동안 기분이 좋아져요" : "놓을 칸을 누르거나 끌어서 옮긴 뒤 설치하세요";
        install.color = farm.CanInstall ? new Color(0.65f, 0.9f, 0.52f) : new Color(0.82f, 0.79f, 0.75f);
    }
}
