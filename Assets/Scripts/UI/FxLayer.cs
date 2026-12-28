using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 날아다니는 작물, 솜사탕 털, 동전, 반짝이처럼 UI 위까지 날아가야 하는 연출.
/// 좌표는 "틀 가운데 = (0,0)" 인 UI 단위입니다. 목장 안에서 생기는 연출은 확대 배율(Zoom)만큼 같이 커집니다.
public class FxLayer : MonoBehaviour
{
    class Item
    {
        public Image image;
        public float time, duration;
        public Action<Image, float> tick;
        public Action done;
        public bool keep = true; // 끝난 뒤 그림을 재사용할지
    }

    RectTransform root;
    ScreenLayout screen;
    readonly List<Item> items = new List<Item>();
    readonly Stack<Image> pool = new Stack<Image>();
    int coinCombo;
    float lastCoinTime;

    public void Init(RectTransform frame)
    {
        screen = Game.I.Screen;
        root = Ui.Rect("FX", frame);
        Ui.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
    }

    public Vector2 FromUi(RectTransform rt) => root.InverseTransformPoint(rt.position);

    void Update()
    {
        // 연출이 끝나면서 새 연출을 추가할 수 있으므로 뒤에서부터 처리
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i];
            item.time += Time.deltaTime;
            if (item.time < 0f) continue;
            item.image.enabled = true;
            item.tick(item.image, Mathf.Clamp01(item.time / item.duration));
            if (item.time < item.duration) continue;

            items.RemoveAt(i);
            if (item.keep)
            {
                item.image.gameObject.SetActive(false);
                pool.Push(item.image);
            }
            else Destroy(item.image.gameObject);
            item.done?.Invoke();
        }
    }

    void Play(string sprite, float size, float delay, float duration, Action<Image, float> tick, Action done = null)
    {
        Image image = pool.Count > 0 ? pool.Pop() : Ui.Image("fx", root, sprite, Color.white);
        image.gameObject.SetActive(true);
        image.transform.SetAsLastSibling();
        image.sprite = Art.Get(sprite);
        image.color = Color.white;
        image.preserveAspect = true;
        image.enabled = false; // 지연 시간이 끝나면 보임
        image.rectTransform.localScale = Vector3.one;
        image.rectTransform.localRotation = Quaternion.identity;
        Ui.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        items.Add(new Item { image = image, time = -delay, duration = duration, tick = tick, done = done });
    }

    // ---------------------------------------------------------------- 게임에서 쓰는 연출들

    /// 수확한 작물이 포물선을 그리며 움직이는 목표(양의 입)로 날아감
    public void CropFly(string sprite, Vector2 fromWorld, Func<Vector2> toWorld, float delay, Action onArrive)
    {
        float height = UnityEngine.Random.Range(180f, 280f);
        float spin = UnityEngine.Random.Range(-220f, 220f);
        Play(sprite, 92f, delay, 0.55f, (img, t) =>
        {
            var rt = img.rectTransform;
            rt.anchoredPosition = Ease.Arc(screen.WorldToUi(fromWorld), screen.WorldToUi(toWorld()), height * screen.Zoom, Mathf.Lerp(t, Ease.InQuad(t), 0.4f));
            rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);
            rt.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.75f, t) * screen.Zoom;
        }, onArrive);
    }

    /// 솜사탕 털이 튀어 올랐다가 정점에서 동전으로 변신 → 상단 골드로 흡수
    public void PuffToCoin(Vector2 fromWorld, int gold, float delay)
    {
        var apexWorld = fromWorld + new Vector2(UnityEngine.Random.Range(-1.7f, 1.7f), UnityEngine.Random.Range(1.5f, 2.5f));
        float spin = UnityEngine.Random.Range(-160f, 160f);
        Play("puff", 105f, delay, 0.5f, (img, t) =>
        {
            float up = Ease.OutQuad(t);
            var p = new Vector2(Mathf.Lerp(fromWorld.x, apexWorld.x, t), Mathf.Lerp(fromWorld.y, apexWorld.y, up));
            img.rectTransform.anchoredPosition = screen.WorldToUi(p);
            img.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(Mathf.Min(1f, t * 1.6f))) * screen.Zoom;
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spin * t);
        }, () =>
        {
            Sparkles(apexWorld, 5);
            CoinFly(screen.WorldToUi(apexWorld), gold, 0f, true);
        });
    }

    /// 여러 개의 동전이 퍼졌다가 골드로 흡수 (퀘스트 보상, 열기구). 합계가 정확히 total이 되도록 나눔
    public void CoinBurst(Vector2 fromUi, int total, int count)
    {
        count = Mathf.Clamp(count, 1, Mathf.Max(1, total));
        for (int i = 0; i < count; i++)
        {
            int amount = total / count + (i < total % count ? 1 : 0);
            var scatter = fromUi + new Vector2(UnityEngine.Random.Range(-130f, 130f), UnityEngine.Random.Range(-60f, 130f));
            Play("coin", 74f, 0f, 0.25f, (img, t) =>
                img.rectTransform.anchoredPosition = Vector2.Lerp(fromUi, scatter, Ease.OutQuad(t)),
                () => CoinFly(scatter, amount, UnityEngine.Random.Range(0f, 0.2f)));
        }
    }

    /// fromFarm: 목장에서 나온 동전. 확대 배율에 맞는 크기로 시작해 골드 아이콘 크기로 바뀌며 날아감
    void CoinFly(Vector2 fromUi, int gold, float delay, bool fromFarm = false)
    {
        // 카메라가 도중에 움직여도 어색하지 않도록 월드 좌표로 기억
        var fromWorld = screen.UiToWorld(fromUi);
        float bend = UnityEngine.Random.Range(-160f, 160f);
        Play("coin", 78f, delay, 0.75f, (img, t) =>
        {
            float hold = 0.2f; // 정점에서 잠깐 반짝! 하고 멈춤
            var from = screen.WorldToUi(fromWorld);
            float startScale = fromFarm ? screen.Zoom : 1f;
            if (t < hold)
            {
                img.rectTransform.anchoredPosition = from;
                img.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1.15f, Ease.OutBack(t / hold)) * startScale;
                return;
            }
            float k = Ease.InQuad((t - hold) / (1f - hold));
            var to = FromUi(Game.I.Hud.GoldIcon);
            var p = Vector2.Lerp(from, to, k);
            p.x += 4f * bend * k * (1f - k);
            img.rectTransform.anchoredPosition = p;
            float flip = Mathf.Abs(Mathf.Cos(k * Mathf.PI * 3f)); // 동전이 빙글 도는 느낌
            float size = Mathf.Lerp(1.15f * startScale, 0.85f, k);
            img.rectTransform.localScale = new Vector3(size * Mathf.Lerp(0.25f, 1f, flip), size, 1f);
        }, () =>
        {
            Game.I.State.AddGold(gold);
            Game.I.Hud.PopGold();
            // 연속으로 들어올수록 음이 살짝 올라감
            coinCombo = Time.time - lastCoinTime < 0.4f ? Mathf.Min(coinCombo + 1, 10) : 0;
            lastCoinTime = Time.time;
            Game.I.Sfx.Play(Sfx.Clip.Coin, 1f + coinCombo * 0.04f, 0.3f);
        });
    }

    /// 땅을 넓히는 동안 피어오르는 먼지
    public void Dust(Vector2 world)
    {
        Play("puff", 90f, 0f, 1f, (img, t) =>
        {
            img.rectTransform.anchoredPosition = screen.WorldToUi(world + new Vector2(0f, t * 0.8f));
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.1f, Ease.OutQuad(t)) * screen.Zoom;
            img.color = new Color(1f, 0.97f, 0.88f, 0.8f * (1f - t));
        });
    }

    /// 부산물·디저트가 톡 튀어나와 인벤토리 버튼으로 날아감. 개수는 이미 늘어나 있고 이것은 연출만
    public void ItemFly(string sprite, string label, int count, Vector2 fromWorld, float delay)
    {
        int shown = Mathf.Min(count, 5);
        for (int i = 0; i < shown; i++)
        {
            bool first = i == 0;
            var top = fromWorld + new Vector2((i - (shown - 1) / 2f) * 0.7f + UnityEngine.Random.Range(-0.15f, 0.15f), UnityEngine.Random.Range(0.9f, 1.3f));
            Play(sprite, 84f, delay + i * 0.07f, 1.15f, (img, t) =>
            {
                const float Up = 0.4f; // 튀어 올라 잠깐 머무는 구간
                var from = screen.WorldToUi(top);
                if (t < Up)
                {
                    float k = t / Up;
                    img.rectTransform.anchoredPosition = Vector2.LerpUnclamped(screen.WorldToUi(fromWorld), from, Ease.OutBack(k));
                    img.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(k));
                    return;
                }
                float move = Ease.InOut((t - Up) / (1f - Up));
                img.rectTransform.anchoredPosition = Ease.Arc(from, FromUi(Game.I.Hud.BagIcon), 90f, move);
                img.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, move);
            }, () =>
            {
                Game.I.Hud.PopBag();
                if (first) Game.I.Hud.ShowGain(sprite, $"{label} +{count}");
            });
        }
    }

    public void CrystalFly(Vector2 fromUi, int amount)
    {
        if (amount <= 0) return;
        Play("crystal", 84f, 0.15f, 0.8f, (img, t) =>
            img.rectTransform.anchoredPosition = Ease.Arc(fromUi, FromUi(Game.I.Hud.CrystalIcon), 80f, Ease.InOut(t)),
            () =>
            {
                Game.I.State.AddCrystal(amount);
                Game.I.Hud.PopCrystal();
            });
    }

    public void Sparkles(Vector2 world, int count, float spread = 80f)
    {
        for (int i = 0; i < count; i++)
        {
            var dir = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)) * Vector3.right * UnityEngine.Random.Range(spread * 0.5f, spread);
            var color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.35f), UnityEngine.Random.value);
            Play("sparkle", UnityEngine.Random.Range(26f, 48f), 0f, 0.45f, (img, t) =>
            {
                img.color = color;
                img.rectTransform.anchoredPosition = screen.WorldToUi(world) + (Vector2)dir * (Ease.OutQuad(t) * screen.Zoom);
                img.rectTransform.localScale = Vector3.one * (Mathf.Sin(t * Mathf.PI) * screen.Zoom);
            });
        }
    }

    /// 무언가 땅에 쿵 떨어졌을 때 양옆으로 퍼지는 먼지
    public void Dust(Vector2 world)
    {
        for (int i = 0; i < 10; i++)
        {
            float angle = i / 10f * Mathf.PI * 2f;
            var from = new Vector2(Mathf.Cos(angle) * 90f, Mathf.Sin(angle) * 45f);
            float reach = UnityEngine.Random.Range(1.7f, 2.3f);
            Play("cloud", UnityEngine.Random.Range(70f, 110f), 0f, 0.5f, (img, t) =>
            {
                img.rectTransform.anchoredPosition = screen.WorldToUi(world) + from * Mathf.Lerp(1f, reach, Ease.OutQuad(t)) + new Vector2(0f, 25f * t);
                img.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.1f, t);
                img.color = new Color(1f, 1f, 1f, 0.9f * (1f - t));
            });
        }
    }

    /// 통 튀어나와 위로 떠오르다 사라지는 글자
    public void Label(Vector2 world, string message)
    {
        var tag = Ui.Image("Label", root, "ui_panel", new Color(1f, 0.93f, 0.6f));
        var text = Ui.Text("Text", tag.transform, 40, TextAnchor.MiddleCenter, Art.Outline);
        text.text = message;
        Ui.Place(text.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(320f, 50f));
        var size = new Vector2(text.preferredWidth + 70f, 80f);
        var fade = tag.gameObject.AddComponent<CanvasGroup>();
        items.Add(new Item
        {
            image = tag, duration = 1.3f, keep = false,
            tick = (img, t) =>
            {
                Ui.Place(img.rectTransform, Ui.Center, Ui.Center, screen.WorldToUi(world) + new Vector2(0f, 60f * Ease.OutQuad(t)), size);
                img.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, Ease.OutBack(Mathf.Min(1f, t * 5f)));
                fade.alpha = Mathf.Clamp01((1f - t) * 4f);
            }
        });
    }

    public void Heart(Vector2 world)
    {
        Play("heart", 54f, 0f, 0.8f, (img, t) =>
        {
            img.rectTransform.anchoredPosition = screen.WorldToUi(world) + new Vector2(Mathf.Sin(t * 8f) * 12f, 90f * Ease.OutQuad(t)) * screen.Zoom;
            img.rectTransform.localScale = Vector3.one * Mathf.Min(1f, t * 6f) * screen.Zoom;
            img.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 3f));
        });
    }
}
