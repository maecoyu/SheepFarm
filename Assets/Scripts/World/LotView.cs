using System.Collections.Generic;
using UnityEngine;

/// 부지 한 곳의 모습: 바닥, 숲, 안개, 확장 중에 두르는 울타리
public class LotView : MonoBehaviour
{
    static readonly Color Grass = new Color32(0xC6, 0xD9, 0x77, 0xFF);
    /// 목장 바깥까지 이어지는 숲의 바닥색
    public static readonly Color Wild = new Color32(0x7F, 0xA8, 0x6B, 0xFF);
    static readonly Color Near = new Color32(0x92, 0xB9, 0x72, 0xFF);    // 지금 넓힐 수 있는 땅
    static readonly Color Picked = new Color32(0xB4, 0xDD, 0x86, 0xFF);  // 확장 창이 열려 있는 땅
    static readonly string[] Low = { "wild_bush", "wild_rock", "wild_stump" };

    public Lot Lot { get; private set; }
    public Vector2 Center => TileGrid.Center(Lot.CenterCell);

    SpriteRenderer ground, rope;
    readonly List<SpriteRenderer> plants = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> fog = new List<SpriteRenderer>();
    readonly List<Vector3> fogSpots = new List<Vector3>();
    float openTime = 99f, nextDust, clearTime;

    public void Init(Lot lot)
    {
        Lot = lot;
        transform.localPosition = Center;
        ground = Farm.NewSprite("Ground", transform, "lot_ground", -3700);
        ground.transform.localScale = Vector3.one * (TileGrid.Width * LandBook.LotSize / 3.84f); // 그림의 폭이 3.84
        rope = Farm.NewSprite("Rope", transform, "lot_rope", -3300);
        rope.transform.localPosition = new Vector3(0f, 0.075f, 0f);

        if (lot.State != LotState.Open)
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                // 뒤쪽 칸에는 낮은 것만 놓아 맞닿은 땅을 가리지 않게 함
                bool back = x < 0 || y < 0;
                var spot = TileGrid.Center(lot.CenterCell + new Vector2Int(x, y));
                plants.Add(Plant(transform, spot, back && Random.value < 0.75f ? Low[Random.Range(0, Low.Length)] : "wild_pine"));
            }
        if (lot.State == LotState.Fog)
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                // 옆 땅으로 넘치지 않게 안쪽으로 모음
                var spot = Vector2.Lerp(Center, TileGrid.Center(lot.CenterCell + new Vector2Int(x, y)), 0.88f);
                fog.Add(Fog(transform, spot, 1f));
                fogSpots.Add(fog[fog.Count - 1].transform.localPosition);
            }
        Refresh();
    }

    /// 안개 한 덩이. spot은 월드 좌표
    public static SpriteRenderer Fog(Transform parent, Vector2 spot, float scale)
    {
        var puff = Farm.NewSprite("Fog", parent, "fog", Farm.OrderFor(spot.y - 0.75f)); // 같은 줄의 나무보다 앞에
        puff.transform.position = spot + new Vector2(Random.Range(-0.2f, 0.2f), 0.35f);
        puff.transform.localScale = new Vector3(scale, scale * 1.15f, 1f) * Random.Range(0.95f, 1.15f);
        puff.flipX = Random.value < 0.5f;
        puff.color = new Color(1f, 1f, 1f, 0.93f);
        return puff;
    }

    /// 안개가 천천히 흔들리다가, 나무가 자라면 바깥으로 흩어짐
    void UpdateFog()
    {
        if (fog.Count == 0) return;
        if (Lot.State != LotState.Fog) clearTime += Time.deltaTime;
        float gone = Mathf.Clamp01(clearTime / 1.6f);
        for (int i = 0; i < fog.Count; i++)
        {
            var away = (Vector2)fogSpots[i] * (gone * 0.8f) + new Vector2(0f, gone * 1.2f);
            fog[i].transform.localPosition = fogSpots[i] + (Vector3)away + new Vector3(Mathf.Sin(Time.time * 0.5f + i * 1.7f) * 0.14f, 0f, 0f);
            fog[i].color = new Color(1f, 1f, 1f, 0.93f * (1f - gone));
        }
        if (gone < 1f) return;
        foreach (var puff in fog) Destroy(puff.gameObject);
        fog.Clear();
    }

    /// 숲의 나무·바위 하나. spot은 월드 좌표
    public static SpriteRenderer Plant(Transform parent, Vector2 spot, string sprite)
    {
        spot += new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.3f, 0.1f));
        var plant = Farm.NewSprite(sprite, parent, sprite, Farm.OrderFor(spot.y));
        plant.transform.position = spot;
        plant.transform.localScale = Vector3.one * Random.Range(0.75f, 0.95f);
        plant.flipX = Random.value < 0.5f;
        return plant;
    }

    public void Refresh()
    {
        rope.enabled = Lot.State == LotState.Expanding || Lot.State == LotState.Ready;
        ground.sortingOrder = Lot.State == LotState.Open ? -3600 : -3700; // 열린 땅이 숲 위에
        // 다 넓혀진 땅은 숲이 옅어져 받을 때가 됐음을 알림
        foreach (var plant in plants) plant.color = new Color(1f, 1f, 1f, Lot.State == LotState.Ready ? 0.35f : 1f);
        ShowGround();
    }

    void ShowGround()
        => ground.color = Lot.State == LotState.Open ? Color.Lerp(Near, Grass, openTime / 0.5f)
            : Lot.State == LotState.Ready || Game.I.LandInfo != null && Game.I.LandInfo.Lot == Lot ? Picked
            : Lot.State == LotState.Expanding || Game.I.State.Land.CanExpand(Lot) ? Near : Wild;

    /// 숲이 걷히는 연출
    public void PlayOpen()
    {
        openTime = 0f;
        for (int i = 0; i < 5; i++)
            Game.I.Fx.Sparkles(Center + new Vector2(Random.Range(-2.4f, 2.4f), Random.Range(-0.9f, 0.9f)), 8, 130f);
    }

    void Update()
    {
        ShowGround();
        UpdateFog();
        if (Lot.State == LotState.Expanding)
        {
            // 나무를 베는 듯 흔들리고 먼지가 남
            for (int i = 0; i < plants.Count; i++)
                plants[i].transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 9f + i * 2f) * 2.5f * Mathf.Max(0f, Mathf.Sin(Time.time * 1.3f + i)));
            if (Time.time > nextDust)
            {
                nextDust = Time.time + Random.Range(0.5f, 1f);
                Game.I.Fx.Dust(Center + new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(-0.8f, 0.8f)));
            }
        }
        if (plants.Count == 0 || Lot.State != LotState.Open) return;
        openTime += Time.deltaTime;
        float left = 1f - Mathf.Clamp01(openTime / 0.4f);
        foreach (var plant in plants)
        {
            plant.transform.localRotation = Quaternion.identity;
            plant.transform.localScale = Vector3.one * (0.85f * left);
        }
        if (left > 0f) return;
        foreach (var plant in plants) Destroy(plant.gameObject);
        plants.Clear();
    }
}
