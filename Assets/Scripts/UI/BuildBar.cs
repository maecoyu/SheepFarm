using UnityEngine;
using UnityEngine.UI;

/// 건설 모드에서 화면 위쪽에 뜨는 띠: 경작지 카드, 안내, [완료]
public class BuildBar : MonoBehaviour
{
    RectTransform root, card;
    Image cardImage;
    Text titleText, helpText;

    public void Init()
    {
        var panel = Ui.Image("Build Bar", Game.I.Screen.Frame, "ui_panel", Art.Cream);
        panel.raycastTarget = true;
        root = panel.rectTransform;
        var top = new Vector2(0.5f, 1f);
        Ui.Place(root, top, top, new Vector2(0f, -Hud.TopBarHeight - Hud.Gap * 2f), new Vector2(1080f, 150f));

        var left = new Vector2(0f, 0.5f);
        cardImage = Ui.Image("Field Card", root, "ui_panel", Color.white);
        card = cardImage.rectTransform;
        Ui.Place(card, left, left, new Vector2(16f, 0f), new Vector2(210f, 122f));
        var icon = Ui.Image("Icon", card, "field_soil", Color.white);
        icon.preserveAspect = true;
        Ui.Place(icon.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 8f), new Vector2(160f, 116f));

        titleText = Ui.Text("Title", root, 38, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(titleText.rectTransform, left, left, new Vector2(248f, 28f), new Vector2(560f, 48f));
        helpText = Ui.Text("Help", root, 29, TextAnchor.MiddleLeft, new Color(0.55f, 0.4f, 0.3f));
        helpText.text = "빈 칸을 누르거나 카드를 끌어다 놓기 / 밭을 끌면 이동";
        Ui.Place(helpText.rectTransform, left, left, new Vector2(248f, -28f), new Vector2(600f, 40f));

        var right = new Vector2(1f, 0.5f);
        var done = Ui.TextButton("완료", root, new Color(0.65f, 0.9f, 0.52f), 38, () => Game.I.Farm.StopBuild(), out _);
        Ui.Place(done.rectTransform, right, right, new Vector2(-18f, 0f), new Vector2(150f, 100f));
        root.gameObject.SetActive(false);
    }

    public void Show(bool show)
    {
        root.gameObject.SetActive(show);
        if (show) Update();
    }

    public bool Over(Vector2 pixel) => Ui.Contains(root, pixel);
    public bool OnCard(Vector2 pixel) => Ui.Contains(card, pixel);

    void Update()
    {
        if (!root.gameObject.activeSelf) return;
        var game = Game.I;
        int price = game.Farm.NextLandPrice;
        string text = price < 0 ? $"경작지를 모두 놓았어요  ({game.Farm.Fields.Count}/{game.Farm.MaxFields})"
            : $"경작지  {price:N0} 골드  ({game.Farm.Fields.Count}/{game.Farm.MaxFields})";
        if (titleText.text != text) titleText.text = text;
        bool can = price >= 0 && game.State.Gold >= price;
        cardImage.color = can ? new Color(1f, 0.9f, 0.55f) : new Color(0.82f, 0.79f, 0.75f);
    }
}
