using UnityEngine;
using UnityEngine.UI;

/// 양 뽑기 화면. 버튼을 누르면 GameConfig의 Sheep Kinds 중 하나가 무작위로 목장에 옵니다.
/// 화려한 연출은 나중에 붙일 예정입니다.
public class GachaScreen : Window
{
    static readonly Color Mystery = new Color(0.36f, 0.23f, 0.16f, 0.35f);

    Image picture, button;
    Text message, countText, question, buttonText, priceText;
    GameObject price;
    float popTime = 1f;

    public void Init()
    {
        CreateFullScreen("양 뽑기", new Color(1f, 0.93f, 0.94f));

        var ring = Ui.Image("Ring", Panel, "round_fill", Art.Outline);
        Ui.Place(ring.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 65f), new Vector2(540f, 540f));
        var stage = Ui.Image("Stage", ring.transform, "round_fill", Color.white);
        Ui.Place(stage.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(524f, 524f));
        picture = Ui.Image("Sheep", stage.transform, "sheep_icon", Mystery);
        picture.preserveAspect = true;
        Ui.Place(picture.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(360f, 330f));
        question = Ui.Text("Question", stage.transform, 170, TextAnchor.MiddleCenter, Color.white);
        question.text = "?";
        Ui.Place(question.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(200f, 200f));

        message = Ui.Text("Message", Panel, 48, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(message.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, -262f), new Vector2(1000f, 60f));

        button = Ui.TextButton("", Panel, Color.white, 46, Draw, out buttonText);
        Ui.Place(button.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 152f), new Vector2(520f, 124f));
        var coin = Ui.Image("Coin", button.transform, "coin", Color.white);
        Ui.Place(coin.rectTransform, Ui.Center, Ui.Center, new Vector2(72f, 0f), new Vector2(62f, 62f));
        priceText = Ui.Text("Price", coin.transform, 46, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(priceText.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(120f, 56f));
        price = coin.gameObject;
        countText = Ui.Text("Count", Panel, 36, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(countText.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 52f), new Vector2(500f, 44f));
    }

    protected override void OnOpen()
    {
        picture.sprite = Art.Get("sheep_icon");
        picture.color = Mystery;
        question.enabled = true;
        message.text = "어떤 양이 찾아올까요?";
        popTime = 1f;
    }

    void Draw()
    {
        var game = Game.I;
        var kinds = game.Config.sheepKinds;
        if (kinds.Length == 0) return;
        if (game.Farm.FlockFull) { game.Hud.Toast("목장이 가득 찼어요!"); return; }
        if (!game.State.TrySpend(game.Config.gachaPrice)) { game.Hud.Toast("골드가 부족해요!"); return; }

        var kind = kinds[Random.Range(0, kinds.Length)];
        game.Farm.AddSheep(kind, game.Farm.SheepEntrance());
        game.State.Quest.Report(QuestKind.Recruit, 1);
        game.Sfx.Play(Sfx.Clip.Fanfare);

        picture.sprite = Art.Get(kind.icon);
        picture.color = Color.white;
        question.enabled = false;
        message.text = $"{Josa.Add(kind.name, "이", "가")} 목장에 왔어요!";
        popTime = 0f;
    }

    protected override void Refresh()
    {
        base.Refresh();
        var game = Game.I;
        bool full = game.Farm.FlockFull;
        countText.text = $"목장의 양 {game.Farm.Flock.Count}/{game.Config.maxSheep}";
        price.SetActive(!full);
        priceText.text = game.Config.gachaPrice.ToString("N0");
        buttonText.text = full ? "목장이 가득 찼어요" : "양 데려오기";
        buttonText.rectTransform.anchoredPosition = new Vector2(full ? 0f : -85f, 0f);
        button.color = !full && game.State.Gold >= game.Config.gachaPrice ? new Color(0.65f, 0.9f, 0.52f) : new Color(0.82f, 0.79f, 0.75f);

        popTime = Mathf.Min(1f, popTime + Time.deltaTime * 3f);
        picture.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, Ease.OutBack(popTime));
    }
}
