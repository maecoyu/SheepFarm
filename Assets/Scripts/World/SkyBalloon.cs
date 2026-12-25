using UnityEngine;

/// 20~30초마다 하늘을 가로지르는 별사탕 열기구. 터치하면 보너스 골드!
public class SkyBalloon : MonoBehaviour
{
    SpriteRenderer sprite;
    float wait, flight;
    bool flying, fromLeft;

    public void Init()
    {
        sprite = Farm.NewSprite("Sprite", transform, "balloon", 5000);
        sprite.enabled = false;
        ResetWait();
    }

    void ResetWait() => wait = Random.Range(Game.I.Config.balloonMinInterval, Game.I.Config.balloonMaxInterval);

    void Update()
    {
        if (!flying)
        {
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            flying = true;
            flight = 0f;
            fromLeft = Random.value < 0.5f;
            Move(); // 이전 위치에 한 프레임 보이지 않도록 먼저 옮긴 뒤 표시
            sprite.enabled = true;
            return;
        }

        flight += Time.deltaTime / Mathf.Max(1f, Game.I.Config.balloonCrossSeconds);
        Move();
        if (flight >= 1f) End();
    }

    void Move()
    {
        var screen = Game.I.Screen;
        float edge = screen.Size.x / 2f / ScreenLayout.UiPerWorld + 1.3f;
        float x = Mathf.Lerp(-edge, edge, fromLeft ? flight : 1f - flight);
        float y = Farm.BalloonY + Mathf.Sin(flight * 20f) * 0.2f;
        // 카메라를 옮기거나 확대/축소해도 항상 같은 크기로 화면 위쪽을 지나가도록 카메라 기준으로 이동
        var cam = (Vector2)screen.Cam.transform.position;
        transform.position = cam + new Vector2(x, y + Game.I.Hud.PlayAreaOffset / ScreenLayout.UiPerWorld) / screen.Zoom;
        transform.localScale = Vector3.one / screen.Zoom;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(flight * 26f) * 5f);
    }

    void End()
    {
        flying = false;
        sprite.enabled = false;
        ResetWait();
    }

    /// 터치 지점이 열기구 위면 보너스를 주고 true
    public bool TryTap(Vector2 world)
    {
        if (!flying) return false;
        var d = (world - (Vector2)transform.position) * Game.I.Screen.Zoom;
        if (Mathf.Abs(d.x) > 1.3f || Mathf.Abs(d.y) > 1.7f) return false;

        var game = Game.I;
        game.Fx.Sparkles(transform.position, 14, 170f);
        game.Fx.CoinBurst(game.Screen.WorldToUi(transform.position), game.Config.balloonGold, 10);
        game.Sfx.Play(Sfx.Clip.Fanfare, 1.15f);
        game.Hud.Toast($"별사탕 열기구 보너스! +{game.Config.balloonGold} 골드");
        End();
        return true;
    }
}
