using UnityEngine;

/// 디저트를 만드는 공방. 누르면 생산 창이 열리고, 완성품이 있으면 먼저 받습니다.
public class Workshop : Structure
{
    public Production Production { get; private set; }

    GameObject badge;
    SpriteRenderer badgeBack, badgeWool, badgeFace, badgeHat, bubble, bubbleIcon;
    WorldBar bar;
    float nextSparkle;

    public void Attach(Production production) => Production = production;

    public override void Init(BuildingData data, Vector2Int cell)
    {
        // 담당 양: 건물 옆의 작은 원형 초상화 + 모자
        badge = Farm.NewChild("Worker Badge", transform);
        badge.transform.localPosition = new Vector3(1.25f, 0.5f, 0f);
        badgeBack = Farm.NewSprite("Back", badge.transform, "badge", 0);
        badgeWool = Farm.NewSprite("Wool", badge.transform, "sheep_icon", 0);
        badgeFace = Farm.NewSprite("Face", badge.transform, "sheep_face", 0);
        badgeWool.transform.localScale = badgeFace.transform.localScale = Vector3.one * 0.25f;
        badgeWool.transform.localPosition = badgeFace.transform.localPosition = SheepOffset(0.25f);
        badgeHat = Farm.NewSprite("Hat", badge.transform, "chef_hat", 0);
        badgeHat.transform.localPosition = new Vector3(0.05f, 0.46f, 0f);
        badgeHat.transform.localScale = Vector3.one * 0.55f;

        bubble = Farm.NewSprite("Done Bubble", transform, "bubble", 2000);
        bubble.transform.localScale = Vector3.one * 1.3f;
        bubbleIcon = Farm.NewSprite("Icon", bubble.transform, "item_milk_pudding", 2001);
        bubbleIcon.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        bubbleIcon.transform.localScale = Vector3.one * 0.55f;
        bar = new WorldBar("Work Bar", transform, 1.8f, 0.26f, new Color(1f, 0.75f, 0.35f));
        bar.Root.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        Farm.MarkOnly(badge);
        Farm.MarkOnly(bubble.gameObject);
        base.Init(data, cell);
    }

    /// 양 그림은 기준점이 발밑일 수 있어, 그림의 가운데가 원의 가운데에 오도록 보정
    static Vector3 SheepOffset(float scale) => -Art.Get("sheep_icon").bounds.center * scale;

    public override void ShowAt(Vector2Int cell)
    {
        base.ShowAt(cell);
        int order = Farm.OrderFor(transform.localPosition.y);
        badgeBack.sortingOrder = order + 1;
        badgeWool.sortingOrder = order + 2;
        badgeFace.sortingOrder = order + 3;
        badgeHat.sortingOrder = order + 4;
    }

    /// 완성 말풍선을 눌렀는지
    public bool BubbleHit(Vector2 world)
    {
        var d = world - (Vector2)bubble.transform.position;
        return bubble.enabled && Mathf.Abs(d.x) < 0.6f && d.y > -0.1f && d.y < 1.2f;
    }

    public void Tap()
    {
        if (Production.HasFinished) Collect();
        else Game.I.WorkshopPage.Open(Production);
    }

    void Collect() => CollectFrom(Production, Foot + new Vector2(0f, 2.6f));

    /// 완성품을 받고 보상을 줌. 생산 창의 [모두 받기]도 이것을 씀
    public static void CollectFrom(Production production, Vector2 fromWorld)
    {
        var game = Game.I;
        int exp = 0, gold = 0;
        float delay = 0f;
        foreach (var job in production.Collect())
        {
            var item = game.Config.Item(job.recipe.outputId);
            game.Fx.ItemFly(item.sprite, item.name, job.count, fromWorld, delay);
            delay += 0.15f;
            exp += job.recipe.exp;
            gold += job.recipe.gold;
        }
        if (delay == 0f) return;
        game.Sfx.Play(Sfx.Clip.Fanfare, 1.3f, 0.3f);
        if (gold > 0) game.Fx.CoinBurst(game.Screen.WorldToUi(fromWorld), gold, 4);
        game.State.AddExp(exp);
    }

    protected override void Update()
    {
        base.Update();
        Production.Tick(Time.deltaTime);

        var worker = Production.Worker;
        badge.SetActive(worker != null);
        if (worker != null) badgeWool.color = worker.Data.wool;

        var job = Production.Current;
        bar.Root.SetActive(job != null);
        if (job != null) bar.Set(job.progress, 1000);

        var finished = Production.Queue.Find(j => j.done);
        bubble.enabled = bubbleIcon.enabled = finished != null && !Game.I.Farm.Building;
        if (finished == null) return;
        bubble.transform.localPosition = new Vector3(0f, 2.75f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.18f, 0f);
        bubbleIcon.sprite = Art.Get(Game.I.Config.Item(finished.recipe.outputId).sprite);
        if (Time.time < nextSparkle) return;
        nextSparkle = Time.time + Random.Range(0.5f, 1f);
        Game.I.Fx.Sparkles((Vector2)bubble.transform.position + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 1f)), 1, 20f);
    }
}
