using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// 마우스/손가락 입력.
/// - 밭에서 시작한 드래그: 수확 (씨앗 선택창이 열려 있으면 심기)
/// - 씨앗 카드에서 시작한 드래그: 훑은 밭에 심기
/// - 빈 땅에서 시작한 드래그: 카메라 이동
/// - 양을 길게 누르기: 집어 올림. 그대로 끌고 가서 손을 떼면 내려놓음
/// - 두 손가락을 벌리거나 오므리기 / 마우스 휠: 확대/축소 (두 손가락을 같이 움직이면 카메라 이동)
/// - 배치 화면: 칸을 누르거나 끌어서 놓을 자리 고르기, 이미 놓인 것을 끌어 옮기기
/// - 포토 모드: 화면을 옮기고 확대/축소만 함. 짧게 터치하면 숨긴 바가 다시 나타남
/// - 짧게 터치: 공방 → 생산 창, 놀이 기구 → 양 태우기, 구름솜 나무 → 성장 창, 빈 밭 → 씨앗 선택, 자라는 밭 → 정보창, 잠긴 땅 → 확장 창
[DefaultExecutionOrder(-50)] // 입력을 가장 먼저 처리해 같은 프레임에 화면에 반영
public class PointerController : MonoBehaviour
{
    enum Drag { None, Harvest, Paint, Seed, Pan, Sheep, Build }

    Drag drag;
    Vector2 startPixel, lastPixel;
    bool moved, acted, wasPressed;
    CropData seed;
    Sheep pressed; // 누르고 있는 양. 손가락이 움직이지 않은 채 시간이 지나면 집어 올림
    Sheep carried;
    Placeable moving; // 배치 화면에서 옮기는 것. 없으면 새로 놓을 상품을 끌고 있는 것
    Vector2 grab;     // 누른 곳에서 그 칸의 가운데까지. 지붕을 잡아도 튀지 않도록

    // 두 번째 손가락이 닿을 수 있으니, 첫 손가락이 닿자마자 수확·심기를 하지 않고 잠깐 기다림
    const float PinchGrace = 0.08f;
    float startTime;
    bool touching;

    // 두 손가락 동작. 두 손가락이 닿으면 시작하고, 모든 손가락을 떼면 끝남
    bool pinching;
    int fingerA, fingerB;
    Vector2 lastCenter;
    float lastSpread;

    void Update()
    {
        UpdateWheel();
        UpdatePinch();

        var pointer = Pointer.current; // 마우스와 터치를 똑같이 다룸
        if (pointer == null) return;
        var pixel = pointer.position.ReadValue();
        bool down = pointer.press.isPressed;

        touching = pointer is Touchscreen;
        if (down && !wasPressed && !pinching) Begin(pixel);
        if (down && drag != Drag.None) Move(pixel);
        if (!down && wasPressed) End();
        wasPressed = down;
    }

    // ---------------------------------------------------------------- 확대/축소

    void UpdateWheel()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        float notches = Mathf.Clamp(mouse.scroll.ReadValue().y, -3f, 3f);
        if (notches == 0f) return;
        var game = Game.I;
        var pixel = mouse.position.ReadValue();
        if (game.UiBlocks(pixel)) return;
        game.Farm.ZoomSmooth(Mathf.Pow(game.Config.zoomWheelStep, notches), pixel);
    }

    void UpdatePinch()
    {
        TouchControl a = null, b = null;
        if (Touchscreen.current != null)
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.isInProgress) continue;
                if (a == null) a = touch;
                else { b = touch; break; }
            }

        if (a == null) { pinching = false; return; }
        if (!pinching && (b == null || !CanPinch(a, b))) return;

        var center = a.position.ReadValue();
        int idA = a.touchId.ReadValue(), idB = 0;
        float spread = 0f;
        if (b != null)
        {
            var other = b.position.ReadValue();
            idB = b.touchId.ReadValue();
            spread = Mathf.Max(1f, (other - center).magnitude);
            center = (center + other) / 2f;
        }

        if (!pinching)
        {
            pinching = true;
            CancelDrag();
        }
        else if (idA == fingerA && idB == fingerB) // 손가락이 바뀐 프레임에는 화면이 튀지 않도록 건너뜀
        {
            var game = Game.I;
            if (b != null) game.Farm.Zoom(spread / lastSpread, lastCenter);
            game.Farm.Pan(game.Screen.ScreenToWorld(center) - game.Screen.ScreenToWorld(lastCenter));
        }
        fingerA = idA;
        fingerB = idB;
        lastCenter = center;
        lastSpread = spread;
    }

    /// 씨앗이나 양을 끌고 있거나 UI에서 시작한 손가락이면 확대/축소하지 않음
    bool CanPinch(TouchControl a, TouchControl b)
        => drag != Drag.Seed && drag != Drag.Sheep && !(drag == Drag.Build && moved) && !Game.I.UiBlocks(a.startPosition.ReadValue()) && !Game.I.UiBlocks(b.startPosition.ReadValue());

    /// 첫 손가락이 하던 일을 멈춤 (짧은 터치로도 치지 않음)
    void CancelDrag()
    {
        if (drag == Drag.Paint && acted) Game.I.Seeds.FinishPlanting();
        drag = Drag.None;
        pressed = null;
    }

    // ---------------------------------------------------------------- 한 손가락

    void Begin(Vector2 pixel)
    {
        var game = Game.I;
        startPixel = lastPixel = pixel;
        startTime = Time.unscaledTime;
        moved = acted = false;
        drag = Drag.None;
        pressed = null;

        if (game.Seeds.IsOpen && (seed = game.Seeds.CropAt(pixel)) != null)
        {
            drag = Drag.Seed;
            return;
        }
        if (game.UiBlocks(pixel)) return;

        game.Info.Close();
        game.LandInfo.Close();
        if (game.Photo.IsOpen) { drag = Drag.Pan; return; }
        var world = game.Screen.ScreenToWorld(pixel);
        if (game.Farm.Balloon.TryTap(world)) return;

        if (game.Farm.Building)
        {
            bool onGhost = game.Farm.OnGhost(world);
            moving = onGhost ? null : game.Farm.ItemAt(world);
            drag = onGhost || moving != null ? Drag.Build : Drag.Pan;
            grab = (moving != null ? TileGrid.Center(moving.Cell) : game.Farm.GhostCenter) - world;
        }
        else if (game.Seeds.IsOpen) drag = game.Farm.FieldAt(world) != null ? Drag.Paint : Drag.Pan;
        else
        {
            // 바로 움직이면 평소처럼 수확·카메라 이동, 가만히 누르고 있으면 집어 올리기
            pressed = game.Farm.SheepAt(world);
            drag = NearOwnedField(world) ? Drag.Harvest : Drag.Pan;
        }
    }

    void Move(Vector2 pixel, bool released = false)
    {
        var game = Game.I;
        // 손가락이 살짝 흔들린 것은 드래그로 치지 않음
        if ((pixel - startPixel).magnitude > UnityEngine.Screen.height * 0.02f) moved = true;
        if (touching && !moved && !released && Time.unscaledTime - startTime < PinchGrace) return;
        if (moved) pressed = null;
        if (pressed != null && !released)
        {
            if (Time.unscaledTime - startTime < game.Config.sheepHoldSeconds) return;
            carried = pressed;
            pressed = null;
            carried.PickUp();
            drag = Drag.Sheep;
        }
        Vector2 a = game.Screen.ScreenToWorld(lastPixel), b = game.Screen.ScreenToWorld(pixel);

        switch (drag)
        {
            case Drag.Pan:
                if (moved) game.Farm.Pan(b - a);
                break;
            case Drag.Sheep:
                game.Farm.EdgeScroll(pixel);
                carried.Carry(game.Screen.ScreenToWorld(pixel));
                break;
            case Drag.Build:
                if (!moved) break;
                game.Farm.EdgeScroll(pixel);
                var target = game.Screen.ScreenToWorld(pixel) + grab;
                if (moving != null) game.Farm.DragItem(moving, target);
                else if (!game.UiBlocks(pixel)) game.Farm.MoveGhost(target);
                break;
            case Drag.Harvest:
                Sweep(a, b, field => { if (field.Ready) { field.Harvest(); acted = true; } });
                break;
            case Drag.Paint:
                if (game.Seeds.Selected != null) Sweep(a, b, field => PaintWith(field, game.Seeds.Selected));
                break;
            case Drag.Seed:
                if (!moved) break;
                game.Seeds.ShowGhost(seed, b);
                if (!game.UiBlocks(pixel)) Sweep(a, b, field => PaintWith(field, seed));
                break;
        }
        lastPixel = pixel;
    }

    void PaintWith(Field field, CropData crop)
    {
        var before = field.Crop;
        Game.I.Seeds.Paint(field, crop);
        if (field.Crop != before) acted = true;
    }

    void End()
    {
        var game = Game.I;
        if (drag == Drag.Harvest || drag == Drag.Paint) Move(lastPixel, true); // 아주 짧은 터치도 놓치지 않도록
        var ended = drag;
        drag = Drag.None;
        pressed = null;
        if (ended == Drag.None) return;
        if (ended == Drag.Sheep) { carried.Drop(); carried = null; return; }
        if (ended == Drag.Build) { EndBuild(); return; }

        if (ended == Drag.Seed || ended == Drag.Paint)
        {
            game.Seeds.ShowGhost(null, Vector2.zero);
            if (acted) { game.Seeds.FinishPlanting(); return; }
        }
        if (moved || acted || ended == Drag.Seed) return;
        if (game.Photo.IsOpen) { game.Photo.ShowBar(true); return; }
        Tap(game.Screen.ScreenToWorld(startPixel));
    }

    void EndBuild()
    {
        var farm = Game.I.Farm;
        if (!moved || moving == null) return;
        // UI 위에서 손을 떼면 제자리로
        farm.MoveItem(moving, Game.I.UiBlocks(lastPixel) ? TileGrid.Center(moving.Cell) : Game.I.Screen.ScreenToWorld(lastPixel) + grab);
        moving = null;
    }

    void Tap(Vector2 world)
    {
        var game = Game.I;
        var field = game.Farm.FieldAt(world);

        if (game.Farm.Building)
        {
            game.Farm.MoveGhost(world);
            return;
        }
        if (!game.Seeds.IsOpen) // 심는 중에는 밭이 먼저
        {
            var workshop = game.Farm.WorkshopAt(world, true) ?? game.Farm.WorkshopAt(world); // 완성 말풍선 먼저
            if (workshop != null) { workshop.Tap(); return; }
            var toy = field == null ? game.Farm.PlaygroundAt(world) : null;
            if (toy != null) { game.Farm.TapPlayground(toy); return; }
            if (field == null && game.Farm.TapLand(world)) return;
            if (field == null && game.Farm.Tree.Contains(world)) { game.Farm.Tree.Tap(); return; }
        }
        if (field == null) { game.Seeds.Close(); return; }

        switch (field.State)
        {
            case FieldState.Empty:
                if (game.Seeds.IsOpen) game.Seeds.Retarget(field);
                else game.Seeds.OpenPlant(field);
                break;
            default:
                game.Seeds.Close();
                game.Info.Show(field);
                break;
        }
    }

    /// 빠르게 훑어도 빠뜨리지 않도록, 지난 위치에서 현재 위치까지 잘게 나눠 검사
    static void Sweep(Vector2 a, Vector2 b, System.Action<Field> action)
    {
        int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.25f), 1, 80);
        for (int i = 0; i <= steps; i++)
        {
            var field = Game.I.Farm.FieldAt(Vector2.Lerp(a, b, i / (float)steps));
            if (field != null) action(field);
        }
    }

    /// 밭 살짝 바깥에서 시작한 스와이프도 수확으로 인정
    static bool NearOwnedField(Vector2 world)
    {
        foreach (var field in Game.I.Farm.Fields)
            if (field.Contains(world, 1.5f)) return true;
        return false;
    }
}
