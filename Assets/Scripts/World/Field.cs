using UnityEngine;

/// Empty: 빈 밭 / Growing: 작물이 자라는 중이거나 다 자람
public enum FieldState { Empty, Growing }

/// 경작지 1칸. 건설 모드에서 놓기 → 심기 → 자람 → 수확. 다 자란 작물은 시들지 않고 기다립니다.
public class Field : MonoBehaviour
{
    static readonly Vector2[] Spots = { new Vector2(-0.03f, 0.85f), new Vector2(-1.0f, 0.2f), new Vector2(0.98f, 0.22f), new Vector2(0f, -0.42f) } /* 흙더미 네 개의 위치 */;

    public FieldState State { get; private set; } = FieldState.Empty;
    public Vector2Int Cell { get; private set; }
    public CropData Crop { get; private set; }
    public float Growth => Crop == null ? 0f : Mathf.Clamp01(grown / Mathf.Max(0.1f, Crop.growSeconds));
    public float SecondsLeft => Crop == null ? 0f : Mathf.Max(0f, Crop.growSeconds - grown);
    public bool Ready => State == FieldState.Growing && Growth >= 1f;

    float grown;            // 심은 뒤 지난 시간(초)
    float readyTime;        // 다 자란 뒤 지난 시간(초)
    float nextSparkle;
    float popTime = 99f;    // 놓거나 심은 직후 땅이 통통 튀는 연출
    SpriteRenderer ground, glow, marker, markerIcon;
    readonly SpriteRenderer[] plants = new SpriteRenderer[4];
    WorldBar bar;

    public void Init(Vector2Int cell)
    {
        ground = Farm.NewSprite("Ground", transform, "field_soil", 0);
        glow = Farm.NewSprite("Glow", transform, "field_glow", 0);
        // 땅 그림은 1칸 규격(512px = 2.56)대로 그려져 있으므로 밭의 배율을 되돌려 원래 크기로
        ground.transform.localScale = glow.transform.localScale = Vector3.one / Farm.FieldScale;
        for (int i = 0; i < plants.Length; i++)
        {
            plants[i] = Farm.NewSprite("Plant", transform, "sprout", 0);
            plants[i].transform.localPosition = Spots[i] + new Vector2(0f, -0.2f);
        }
        bar = new WorldBar("Grow Bar", transform, 1.3f, 0.2f, new Color(0.62f, 0.9f, 0.5f));
        bar.Root.transform.localPosition = new Vector3(0f, -0.86f, 0f);

        marker = Farm.NewSprite("Marker", transform, "bubble", 0);
        markerIcon = Farm.NewSprite("Icon", marker.transform, "sprout", 0);
        // 새싹 그림은 기준점이 아래쪽이라 높이를 맞춰 줌
        markerIcon.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        MoveTo(cell);
    }

    // ---------------------------------------------------------------- 상태 바꾸기

    public void MoveTo(Vector2Int cell)
    {
        Cell = cell;
        ShowAt(cell);
    }

    /// 옮기는 동안 잠깐 다른 칸에 보여 줌 (자리는 아직 바뀌지 않음)
    public void ShowAt(Vector2Int cell)
    {
        transform.localPosition = TileGrid.Center(cell);
        int depth = (cell.x + cell.y) * 2; // 클수록 화면 앞쪽(아래)이라 나중에 그려짐
        ground.sortingOrder = -3000 + depth;
        glow.sortingOrder = -2999 + depth;
        marker.sortingOrder = 2000 + depth;
        markerIcon.sortingOrder = 2001 + depth;
    }

    /// 땅에 놓인 순간의 연출
    public void Placed()
    {
        popTime = 0f;
        Game.I.Fx.Sparkles(transform.position, 14, 150f);
        Game.I.Sfx.Play(Sfx.Clip.Poof, 0.8f);
    }

    /// 작물을 심거나 바꿈. 다 자란 작물이 있으면 버리지 않고 먼저 수확합니다.
    public void Plant(CropData crop)
    {
        if (crop == null || crop == Crop) return;
        if (Ready) Harvest();
        Crop = crop;
        State = FieldState.Growing;
        Restart();
        popTime = 0f;
        Game.I.Fx.Sparkles(transform.position, 4, 80f);
        Game.I.Sfx.Play(Sfx.Clip.Harvest, Random.Range(0.7f, 0.8f));
        Game.I.State.Quest.Report(QuestKind.Plant, 1);
    }

    void Restart()
    {
        grown = 0f;
        readyTime = 0f;
        nextSparkle = 0f;
    }

    public void Harvest()
    {
        if (!Ready) return;
        var crop = Crop;
        Restart();
        if (!Game.I.Config.autoReplant)
        {
            Crop = null;
            State = FieldState.Empty;
        }

        var game = Game.I;
        game.State.AddExp(game.Config.expPerHarvest);
        game.State.Quest.Report(QuestKind.Harvest, 1);
        game.Sfx.Play(Sfx.Clip.Harvest, Random.Range(0.95f, 1.15f));
        game.Fx.Sparkles(transform.position, 6, 110f);

        // 밭 한 칸의 작물은 모두 같은 양에게 → "밥 1회"
        var sheep = game.Farm.HungriestSheep();
        sheep.Reserve(crop.food);
        for (int i = 0; i < plants.Length; i++)
        {
            bool last = i == plants.Length - 1;
            var start = (Vector2)plants[i].transform.position + new Vector2(0f, 0.4f);
            game.Fx.CropFly(crop.sprite, start, () => sheep.MouthPosition, i * 0.07f,
                () => sheep.Eat(crop.food / plants.Length, last));
        }
    }

    /// 손가락(월드 좌표)이 마름모 안에 있는지. margin이 클수록 후하게 판정합니다.
    public bool Contains(Vector2 world, float margin = 1.05f)
        => TileGrid.Distance(world, transform.position) <= margin;

    // ---------------------------------------------------------------- 그리기

    void Update()
    {
        if (State == FieldState.Growing) grown += Time.deltaTime;
        if (Ready) readyTime += Time.deltaTime;

        popTime += Time.deltaTime;
        float pop = popTime < 0.4f ? Mathf.Sin(popTime / 0.4f * Mathf.PI * 2f) * (1f - popTime / 0.4f) * 0.12f : 0f;
        transform.localScale = new Vector3(1f + pop, 1f - pop, 1f) * Farm.FieldScale;

        DrawPlants();
        DrawGlow();
        DrawMarker();

        bar.Root.SetActive(State == FieldState.Growing && !Ready);
        bar.Set(Growth, 1000);

        if (Ready && readyTime > nextSparkle)
        {
            nextSparkle = readyTime + Random.Range(0.6f, 1.2f);
            var spot = (Vector2)transform.position + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.1f, 0.6f));
            Game.I.Fx.Sparkles(spot, 1, 20f);
        }
    }

    void DrawPlants()
    {
        float ratio = Growth;
        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            plant.enabled = State == FieldState.Growing;
            if (!plant.enabled) continue;

            bool sprout = ratio < 0.35f;
            plant.sprite = Art.Get(sprout ? "sprout" : Crop.sprite);
            plant.sortingOrder = Farm.OrderFor(plant.transform.position.y);

            float size = sprout ? Mathf.Lerp(0.3f, 1f, ratio / 0.35f) : Mathf.Lerp(0.4f, 0.8f, (ratio - 0.35f) / 0.65f);
            float squash = 0f, tilt = 0f;
            if (Ready)
            {
                size = Mathf.LerpUnclamped(0.8f, 1f, Ease.OutBack(Mathf.Min(1f, readyTime * 4f)));
                float wave = readyTime * 7f + i * 0.9f;
                squash = Mathf.Sin(wave) * 0.09f;
                tilt = Mathf.Sin(wave * 0.5f) * 7f;
            }
            plant.transform.localScale = new Vector3(size * (1f + squash), size * (1f - squash), 1f);
            plant.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }

    void DrawGlow()
    {
        float alpha = 0f;
        if (Game.I.Seeds.Target == this) alpha = 0.32f + 0.18f * Mathf.Sin(Time.time * 6f);
        else if (Ready) alpha = 0.14f + 0.12f * Mathf.Sin(readyTime * 5f);
        glow.color = new Color(1f, 1f, 1f, alpha);
    }

    /// 빈 밭에는 새싹 말풍선
    void DrawMarker()
    {
        marker.enabled = markerIcon.enabled = State == FieldState.Empty && !Game.I.Farm.Building;
        if (!marker.enabled) return;
        marker.transform.localPosition = new Vector3(0f, -0.1f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.15f, 0f);
    }
}
