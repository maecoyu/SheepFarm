using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum SheepMotion { Idle, Walk, Run, Jump, Shake, Eat, Held }

/// 파츠로 조립한 양(Assets/Resources/Sheep.prefab)을 조종하는 리모컨.
/// 동작 자체는 Assets/Sheep/Animations 의 애니메이션 클립에 들어 있습니다.
[RequireComponent(typeof(Animator))]
public class SheepRig : MonoBehaviour
{
    [Tooltip("털 색을 바꿀 때 함께 물드는 부분")]
    public WoolMesh[] wool;
    public SpriteRenderer tail;
    [Tooltip("먹기 동작에서 입에 무는 풀")]
    public SpriteRenderer grass;
    public Transform mouth;
    [Tooltip("뼈대의 뿌리. 뛰어오를 때 위로 올라감")]
    public Transform root;

    [Header("기본 느낌 (SheepMotion 화면에 보이는 숫자와 같음)")]
    [Tooltip("모든 동작의 재생 속도. 걷는 속도와 먹기·털기 시간도 함께 맞춰짐")]
    [Range(0.2f, 2f)] public float baseSpeed = 0.8f;
    [Tooltip("둥실거림 배율. 각 털의 Float Amount에 곱해짐")]
    [Range(0f, 4f)] public float woolFloat = 0.25f;
    [Tooltip("출렁임 배율. 각 털의 Bounce에 곱해짐")]
    [Range(0f, 3f)] public float woolBounce = 1.25f;

    /// 몸을 털고 뿅 뛰어오르는 순간 (Shake 클립에 들어 있는 이벤트)
    public event Action WoolPopped;

    public SheepMotion Motion { get; private set; } = SheepMotion.Idle;

    /// 지금 땅에서 얼마나 떠 있는지 (그림자를 줄일 때 사용)
    public float Lift => Mathf.Max(0f, root.localPosition.y);
    /// 기본 재생 속도에 곱하는 배율 (1 = 기본)
    public float Speed { set => animator.speed = value * baseSpeed; }
    public int SortingOrder { set => group.sortingOrder = value; }

    Animator animator;
    SortingGroup group;

    void Awake()
    {
        animator = GetComponent<Animator>();
        group = GetComponent<SortingGroup>();
        ApplyFeel();
    }

    /// 기본 느낌 숫자를 실제 동작과 털에 반영
    public void ApplyFeel()
    {
        Speed = 1f;
        foreach (var part in wool)
        {
            part.floatScale = woolFloat;
            part.bounceScale = woolBounce;
        }
    }

    /// 다른 동작으로 부드럽게 이어 붙임. restart: 이미 같은 동작이어도 처음부터
    public void Play(SheepMotion motion, float blend = 0.12f, bool restart = false)
    {
        if (motion == Motion && !restart) return;
        Motion = motion;
        animator.CrossFadeInFixedTime(motion.ToString(), blend, 0, 0f);
    }

    public void SetWoolColor(Color color)
    {
        foreach (var part in wool) part.color = color;
        tail.color = color;
    }

    // Shake 클립의 애니메이션 이벤트가 부르는 함수. 이름을 바꾸면 클립의 이벤트도 바꿔야 합니다.
    void OnWoolPop() => WoolPopped?.Invoke();
}
