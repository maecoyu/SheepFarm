using System.Collections.Generic;
using UnityEngine;

/// 건설 모드. 건설창에서 고른 것을 격자 위에 미리 보여 주고, 끌어서 옮긴 뒤 체크 버튼으로 설치합니다.
/// 설치하면 옆 칸으로 옮겨 가 계속 이어서 지을 수 있고, X를 누르면 끝납니다.
public class Placer : MonoBehaviour
{
    static readonly Color Good = new Color(0.45f, 1f, 0.4f), Bad = new Color(1f, 0.2f, 0.15f);

    public bool Active => data != null;

    BuildData data;
    Vector2Int cell;
    Vector2Int direction = Vector2Int.right; // 이어 짓는 방향
    Transform ghost, grid;
    SpriteRenderer preview, tint;
    readonly Dictionary<Vector2Int, SpriteRenderer> cells = new Dictionary<Vector2Int, SpriteRenderer>();
    RectTransform buttons;
    Farm farm;

    public void Init()
    {
        farm = Game.I.Farm;

        grid = Farm.NewChild("Build Grid", transform).transform;
        for (int x = -IsoGrid.Radius; x <= IsoGrid.Radius; x++)
        for (int y = -IsoGrid.Radius; y <= IsoGrid.Radius; y++)
        {
            var at = new Vector2Int(x, y);
            var tile = Farm.NewSprite("Cell", grid, "tile_ground", -3500);
            tile.color = new Color(1f, 1f, 1f, 0.4f);
            tile.transform.localPosition = IsoGrid.ToWorld(at);
            tile.transform.localScale = Vector3.one * (Farm.TileScale * 0.93f); // 틈이 보여 격자처럼 보이도록
            cells[at] = tile;
        }
        grid.gameObject.SetActive(false);

        ghost = Farm.NewChild("Build Preview", transform).transform;
        ghost.localScale = Vector3.one * Farm.FieldScale;
        preview = Farm.NewSprite("Picture", ghost, "field_soil", 3000);
        preview.transform.localPosition = new Vector3(0f, -0.14f, 0f);
        // 지을 수 있으면 초록, 없으면 빨강으로 덮는 마름모
        tint = Farm.NewSprite("Tint", ghost, "tile_ground", 3001);
        tint.transform.localScale = Vector3.one * 0.94f;
        ghost.gameObject.SetActive(false);

        buttons = Ui.Rect("Build Buttons", Game.I.Screen.Frame);
        Ui.Place(buttons, Ui.Center, Ui.Center, Vector2.zero, new Vector2(280f, 120f));
        Button("icon_close", -72f, End);
        Button("icon_check", 72f, Confirm);
        buttons.gameObject.SetActive(false);
    }

    void Button(string icon, float x, System.Action onClick)
    {
        var image = Ui.Image(icon, buttons, icon, Color.white);
        Ui.Place(image.rectTransform, Ui.Center, Ui.Center, new Vector2(x, 0f), new Vector2(112f, 112f));
        Ui.Clickable(image, onClick);
    }

    // ---------------------------------------------------------------- 시작과 끝

    public void Begin(BuildData building)
    {
        // 지금 보고 있는 화면 가운데에서 가장 가까운 빈칸부터
        if (!farm.NearestFree(Game.I.Screen.UiToWorld(Vector2.zero), out var start))
        {
            Game.I.Hud.Toast("더 지을 빈 땅이 없어요!");
            return;
        }
        Game.I.Crops.Close();
        Game.I.Info.Close();
        data = building;
        cell = start;
        preview.sprite = Art.Get(building.sprite);
        foreach (var pair in cells) pair.Value.enabled = farm.IsFree(pair.Key);
        SetVisible(true);
        Draw();
        ghost.localPosition = IsoGrid.ToWorld(cell);
    }

    public void End()
    {
        data = null;
        SetVisible(false);
    }

    void SetVisible(bool show)
    {
        grid.gameObject.SetActive(show);
        ghost.gameObject.SetActive(show);
        buttons.gameObject.SetActive(show);
        Game.I.Hud.ShowBuildGuide(show ? data : null);
    }

    void Confirm()
    {
        var game = Game.I;
        if (!farm.IsFree(cell))
        {
            game.Hud.Toast("여기에는 지을 수 없어요. 초록색 칸으로 옮겨 주세요!");
            return;
        }
        if (!game.State.TrySpend(data.price))
        {
            game.Hud.Toast("골드가 부족해요!");
            return;
        }
        farm.AddField(cell).PlayBuilt(data.name);
        cells[cell].enabled = false;
        game.State.Quest.Report(QuestKind.Build, 1);

        if (game.State.Gold < data.price || !NextCell(out var next)) { End(); return; }
        direction = next - cell;
        cell = next;
    }

    /// 이어서 지을 칸: 짓던 방향 → 옆 칸 → 가장 가까운 빈칸
    bool NextCell(out Vector2Int next)
    {
        next = cell + direction;
        if (Mathf.Abs(direction.x) + Mathf.Abs(direction.y) == 1 && farm.IsFree(next)) return true;
        foreach (var side in IsoGrid.Neighbors)
        {
            next = cell + side;
            if (farm.IsFree(next)) return true;
        }
        return farm.NearestFree(IsoGrid.ToWorld(cell), out next);
    }

    // ---------------------------------------------------------------- 옮기기

    /// 미리보기를 잡았는지 (손가락은 두꺼우므로 넉넉하게)
    public bool Grabs(Vector2 world)
    {
        var d = world - IsoGrid.ToWorld(cell);
        return Mathf.Abs(d.x) / IsoGrid.HalfWidth + Mathf.Abs(d.y) / IsoGrid.HalfHeight <= 1.5f;
    }

    /// 손가락이 있는 칸으로 옮김. 격자 바깥으로는 나가지 않음
    public void MoveTo(Vector2 world)
    {
        var to = IsoGrid.ToCell(world);
        to.x = Mathf.Clamp(to.x, -IsoGrid.Radius, IsoGrid.Radius);
        to.y = Mathf.Clamp(to.y, -IsoGrid.Radius, IsoGrid.Radius);
        if (to == cell) return;
        cell = to;
        Game.I.Sfx.Play(Sfx.Clip.Tap, 1.3f, 0.2f);
    }

    public bool Over(Vector2 pixel) => Ui.Contains(buttons, pixel);

    void LateUpdate()
    {
        if (Active) Draw();
    }

    void Draw()
    {
        var target = (Vector3)IsoGrid.ToWorld(cell);
        ghost.localPosition = Vector3.Lerp(ghost.localPosition, target, 1f - Mathf.Exp(-25f * Time.deltaTime));
        preview.color = new Color(1f, 1f, 1f, 0.9f);
        var color = farm.IsFree(cell) ? Good : Bad;
        color.a = 0.5f + 0.15f * Mathf.Sin(Time.time * 6f);
        tint.color = color;

        // 버튼은 미리보기 바로 아래. 화면 밖으로 나가면 안쪽으로 당김
        var screen = Game.I.Screen;
        var p = screen.WorldToUi(ghost.position) + new Vector2(0f, -170f);
        float maxX = screen.Size.x / 2f - 170f, minY = -screen.Size.y / 2f + 90f;
        if (p.y < minY) p.y = screen.WorldToUi(ghost.position).y + 170f;
        p.y = Mathf.Clamp(p.y, minY, screen.Size.y / 2f - Hud.TopBarHeight - 220f);
        p.x = Mathf.Clamp(p.x, -maxX, maxX);
        buttons.anchoredPosition = p;
    }
}
