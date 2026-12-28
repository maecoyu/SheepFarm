using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// 양의 동작을 하나씩 크게 보는 화면 (Assets/Scenes/SheepMotion.unity 를 열고 Play).
/// 게임에는 쓰이지 않습니다.
public class SheepMotionViewer : MonoBehaviour
{
    static readonly (SheepMotion motion, string label)[] Motions =
    {
        (SheepMotion.Idle, "가만히"), (SheepMotion.Walk, "걷기"), (SheepMotion.Run, "달리기"),
        (SheepMotion.Jump, "펄쩍펄쩍"), (SheepMotion.Shake, "털기 + 뿅"), (SheepMotion.Eat, "풀 먹기"),
        (SheepMotion.Held, "들려서 버둥"),
    };
    static readonly Color On = new Color(1f, 0.86f, 0.55f);
    const float ShakeLength = 1.6f, ShakePause = 0.7f;

    class Puff { public SpriteRenderer image; public Vector2 velocity; public float age; }

    SheepRig rig;
    ScreenLayout screen;
    SpriteRenderer shadow;
    readonly List<SpriteRenderer> tufts = new List<SpriteRenderer>();
    readonly List<Puff> puffs = new List<Puff>();
    readonly Dictionary<SheepMotion, Image> buttons = new Dictionary<SheepMotion, Image>();
    float[] baseFloat, baseBounce;

    SheepMotion motion;
    float shakeTime, ground;
    float speed = 1f, woolFloat = 1f, woolBounce = 1f;
    bool choco;

    void Start()
    {
        rig = FindAnyObjectByType<SheepRig>();
        rig.WoolPopped += PopWool;
        baseFloat = Array.ConvertAll(rig.wool, w => w.floatAmount);
        baseBounce = Array.ConvertAll(rig.wool, w => w.bounce);

        screen = gameObject.AddComponent<ScreenLayout>();
        screen.Init();
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        shadow = NewSprite("shadow", -10);
        shadow.transform.localPosition = rig.transform.position + new Vector3(0f, 0.1f, 0f);
        for (int i = 0; i < 9; i++)
        {
            bool front = i % 2 == 0;
            var tuft = NewSprite("grass", front ? 100 : -20);
            tuft.transform.localPosition = new Vector3(i * 2.6f - 10.4f, front ? -2.6f : -1.3f, 0f);
            tuft.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tuft.transform.localScale = Vector3.one * 0.8f;
            tufts.Add(tuft);
        }
        BuildUi();
        Select(SheepMotion.Idle);
    }

    SpriteRenderer NewSprite(string sprite, int order)
    {
        var renderer = new GameObject(sprite).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sprite = Art.Get(sprite);
        renderer.sortingOrder = order;
        return renderer;
    }

    // ---------------------------------------------------------------- 화면

    void BuildUi()
    {
        var bottom = new Vector2(0.5f, 0f);
        for (int i = 0; i < Motions.Length; i++)
        {
            var (kind, label) = Motions[i];
            var button = Ui.TextButton(label, screen.Frame, Color.white, 40, () => Select(kind), out _);
            Ui.Place(button.rectTransform, bottom, Ui.Center, new Vector2((i - (Motions.Length - 1) / 2f) * 262f, 90f), new Vector2(246f, 110f));
            buttons[kind] = button;
        }

        Stepper(0, "재생 속도", 0.1f, 0.2f, 2f, () => speed, v => speed = v);
        Stepper(1, "둥실거림", 0.25f, 0f, 4f, () => woolFloat, v => woolFloat = v);
        Stepper(2, "출렁임", 0.25f, 0f, 3f, () => woolBounce, v => woolBounce = v);

        var color = Ui.TextButton("털 색 바꾸기", screen.Frame, Color.white, 36, () =>
        {
            choco = !choco;
            rig.SetWoolColor(choco ? new Color(0.72f, 0.54f, 0.45f) : Color.white);
        }, out _);
        Ui.Place(color.rectTransform, Vector2.one, Vector2.one, new Vector2(-30f, -30f), new Vector2(280f, 90f));
    }

    /// 이름  [-] 값 [+]
    void Stepper(int row, string label, float step, float min, float max, Func<float> get, Action<float> set)
    {
        var corner = new Vector2(0f, 1f);
        float y = -75f - row * 105f;
        var name = Ui.Text(label, screen.Frame, 40, TextAnchor.MiddleLeft, Art.Outline);
        name.text = label;
        Ui.Place(name.rectTransform, corner, new Vector2(0f, 0.5f), new Vector2(40f, y), new Vector2(200f, 50f));
        var value = Ui.Text(label + " 값", screen.Frame, 40, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(value.rectTransform, corner, Ui.Center, new Vector2(390f, y), new Vector2(110f, 50f));

        void Change(float amount)
        {
            set(Mathf.Clamp(get() + amount, min, max));
            value.text = get().ToString("0.0#");
            Apply();
        }
        var minus = Ui.TextButton("-", screen.Frame, Color.white, 48, () => Change(-step), out _);
        Ui.Place(minus.rectTransform, corner, Ui.Center, new Vector2(285f, y), new Vector2(90f, 90f));
        var plus = Ui.TextButton("+", screen.Frame, Color.white, 48, () => Change(step), out _);
        Ui.Place(plus.rectTransform, corner, Ui.Center, new Vector2(495f, y), new Vector2(90f, 90f));
        Change(0f);
    }

    void Apply()
    {
        rig.Speed = speed;
        for (int i = 0; i < rig.wool.Length; i++)
        {
            rig.wool[i].floatAmount = baseFloat[i] * woolFloat;
            rig.wool[i].bounce = baseBounce[i] * woolBounce;
        }
    }

    void Select(SheepMotion next)
    {
        motion = next;
        shakeTime = 0f;
        foreach (var pair in buttons) pair.Value.color = pair.Key == next ? On : Color.white;
        rig.Play(next, 0.12f, true);
    }

    // ---------------------------------------------------------------- 매 프레임

    void Update()
    {
        float dt = Time.deltaTime * speed;

        // 털기는 한 번 하고 끝나는 동작이라, 잠깐 쉬었다가 다시 보여 줌
        if (motion == SheepMotion.Shake)
        {
            shakeTime += dt;
            if (shakeTime >= ShakeLength) rig.Play(SheepMotion.Idle);
            if (shakeTime >= ShakeLength + ShakePause) Select(SheepMotion.Shake);
        }

        // 걷거나 달릴 때는 양 대신 바닥의 풀이 뒤로 지나감
        float pace = motion == SheepMotion.Walk ? 1.8f : motion == SheepMotion.Run ? 4.4f : 0f;
        ground = Mathf.Lerp(ground, pace, 1f - Mathf.Exp(-8f * Time.deltaTime));
        foreach (var tuft in tufts)
        {
            var p = tuft.transform.localPosition;
            p.x -= ground * dt;
            if (p.x < -11.7f) p.x += 23.4f;
            tuft.transform.localPosition = p;
        }

        float air = Mathf.Clamp01(rig.Lift / 1.2f);
        shadow.transform.localScale = new Vector3(2.1f, 1.5f, 1f) * (1f - air * 0.4f);

        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var puff = puffs[i];
            puff.age += dt;
            puff.velocity += new Vector2(-puff.velocity.x * 1.5f, -4f) * dt;
            puff.image.transform.localPosition += (Vector3)(puff.velocity * dt);
            puff.image.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1.6f - puff.age) / 0.5f));
            if (puff.age < 1.6f) continue;
            Destroy(puff.image.gameObject);
            puffs.RemoveAt(i);
        }
    }

    void PopWool()
    {
        for (int i = 0; i < 7; i++)
        {
            // 양 뒤에서 나와 부채꼴로 퍼짐 (얼굴을 가리지 않도록)
            float angle = Mathf.PI * (0.5f - (i - 3) * 0.14f);
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var image = NewSprite("puff", -5);
            image.transform.localPosition = rig.transform.position + new Vector3(way.x * 1.6f, 2f + way.y * 1.4f, 0f);
            image.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.9f, 1.4f);
            puffs.Add(new Puff { image = image, velocity = way * UnityEngine.Random.Range(6f, 8f) });
        }
    }
}
