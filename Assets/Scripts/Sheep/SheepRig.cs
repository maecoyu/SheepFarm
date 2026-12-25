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

    /// 몸을 털고 뿅 뛰어오르는 순간 (Shake 클립에 들어 있는 이벤트)
    public event Action WoolPopped;

    public SheepMotion Motion { get; private set; } = SheepMotion.Idle;

    /// 지금 땅에서 얼마나 떠 있는지 (그림자를 줄일 때 사용)
    public float Lift => Mathf.Max(0f, root.localPosition.y);
    public float Speed { set => animator.speed = value; }
    public int SortingOrder { set => group.sortingOrder = value; }

    Animator animator;
    SortingGroup group;

    void Awake()
    {
        animator = GetComponent<Animator>();
        group = GetComponent<SortingGroup>();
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
