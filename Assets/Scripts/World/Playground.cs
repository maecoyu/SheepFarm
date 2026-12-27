using UnityEngine;

/// 놀이 기구. 양이 올라타면 잠시 놀고 기분이 좋아집니다.
/// 여기서는 기구의 움직임과 양이 앉는 자리만 정하고, 오르내리는 동작은 Sheep에 있습니다.
public class Playground : Structure
{
    // 그림(Docs/ArtGuide.md 규격) 속의 자리. 바닥 가운데에서 잰 월드 단위
    const float SwingTop = 4.1f, SwingRope = 3.25f, SwingRopeX = 1.35f;
    const float SeesawTop = 0.86f, SeesawSeat = -1.35f;
    const float BedHeight = 0.42f, BounceSeconds = 0.75f;

    /// 타고 있거나 타러 오는 중인 양. 한 번에 한 마리
    public Sheep Rider { get; private set; }
    public bool Riding { get; private set; }
    /// 양이 앉는 자리의 발밑 (월드)
    public Vector2 Seat { get; private set; }
    public float SeatAngle { get; private set; }
    public int SeatOrder => Farm.OrderFor(Foot.y) + 5;

    Transform arm;         // 흔들리는 부분
    float power;           // 0이면 멈춤, 1이면 힘차게
    float clock;

    public override void Init(BuildingData data, Vector2Int cell)
    {
        if (data.play != PlayKind.Trampoline)
        {
            arm = Farm.NewChild("Arm", transform).transform;
            arm.localPosition = new Vector3(0f, data.play == PlayKind.Swing ? SwingTop : SeesawTop, 0f);
        }
        if (data.play == PlayKind.Swing)
        {
            Part("play_swing_rope", new Vector2(-SwingRopeX, 0f));
            Part("play_swing_rope", new Vector2(SwingRopeX, 0f));
            Part("play_swing_seat", new Vector2(0f, -SwingRope));
        }
        else if (data.play == PlayKind.Seesaw) Part("play_seesaw_board", Vector2.zero);
        base.Init(data, cell);
        // 건설 화면의 그림은 한 장이지만, 놓인 뒤에는 움직이는 부분을 따로 그림
        if (data.play == PlayKind.Swing) picture.sprite = Art.Get("play_swing_frame");
        else if (data.play == PlayKind.Seesaw) picture.sprite = Art.Get("play_seesaw_base");
        Animate();
    }

    void Part(string sprite, Vector2 position) => Farm.NewSprite(sprite, arm, sprite, 0).transform.localPosition = position;

    public override void ShowAt(Vector2Int cell)
    {
        base.ShowAt(cell);
        if (arm == null) return;
        foreach (var part in arm.GetComponentsInChildren<SpriteRenderer>()) part.sortingOrder = picture.sortingOrder + 2;
    }

    public bool TryReserve(Sheep sheep)
    {
        if (Rider != null) return false;
        Rider = sheep;
        return true;
    }

    public void StartRide()
    {
        Riding = true;
        clock = 0f;
    }

    public void Leave()
    {
        Rider = null;
        Riding = false;
    }

    protected override void Update()
    {
        base.Update();
        clock += Time.deltaTime;
        power = Mathf.MoveTowards(power, Riding ? 1f : 0f, Time.deltaTime * 1.5f);
        Animate();
    }

    void Animate()
    {
        SeatAngle = 0f;
        switch (Data.play)
        {
            case PlayKind.Swing:
                SeatAngle = Mathf.Sin(clock * 2.6f) * 17f * power;
                arm.localRotation = Quaternion.Euler(0f, 0f, SeatAngle);
                Seat = arm.TransformPoint(new Vector3(0f, -SwingRope + 0.1f, 0f));
                break;
            case PlayKind.Seesaw:
                SeatAngle = Mathf.Lerp(-7f, Mathf.Sin(clock * 3.6f) * 12f, power); // 비어 있으면 마시멜로 쪽으로 기움
                arm.localRotation = Quaternion.Euler(0f, 0f, SeatAngle);
                Seat = arm.TransformPoint(new Vector3(SeesawSeat, 0.1f, 0f));
                break;
            default:
                float height = Mathf.Abs(Mathf.Sin(clock / BounceSeconds * Mathf.PI)) * power;
                Seat = (Vector2)transform.position + new Vector2(0f, BedHeight - 0.12f * power * (1f - height) + height * 1.5f);
                picture.transform.localScale = new Vector3(1f + 0.03f * power * (1f - height), 1f - 0.06f * power * (1f - height), 1f);
                break;
        }
    }
}
