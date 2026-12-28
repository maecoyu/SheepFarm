using UnityEngine;

/// 솜사탕 양. 돌아다니다가 → 풀을 먹고 → 배부르면 몸을 부르르 털고 뿅 뛰면서 솜사탕 털을 뿜습니다.
/// 길게 누르면 등 털을 잡혀 들어 올려지고(Held), 내려놓은 곳에서 지냅니다.
/// 여기서는 "언제 어떤 동작을 할지"만 정합니다. 동작의 모양은 애니메이션 클립(Assets/Sheep/Animations)에 있습니다.
public class Sheep : MonoBehaviour
{
    const float Full = 100f;          // 기분이 보통일 때 털을 만드는 데 필요한 먹이
    const float EatDuration = 0.55f;
    const float EatClip = 2f;         // 먹기 클립의 길이
    const float ShakeSpeed = 1.25f;   // 털기 동작의 재생 속도
    const float ShakeDuration = 1.6f / ShakeSpeed;
    const float JumpClip = 0.95f;
    const float RunSpeed = 2.2f;      // 걷기의 몇 배로 달리는지

    public float Fullness { get; private set; }
    public float ExpectedFullness => Fullness + incoming;
    /// 지금 기분에서 털을 만드는 데 필요한 먹이
    public float Need => Full * Record.FoodScale;
    /// 양의 기본 재생 속도에 맞춘 시간. 동작 길이를 잴 때는 이것을 써야 동작이 중간에 잘리지 않음
    float MotionDelta => Time.deltaTime * rig.baseSpeed;
    public Vector2 MouthPosition => (Vector2)transform.position + new Vector2(1.0f * facing, 1.05f);

    Farm farm;
    SheepRig rig;
    SpriteRenderer shadow, bubble, bubbleIcon, cloud;
    WorldBar bar;

    Vector2 spot, goal;       // 목초지 안쪽 좌표
    float waitTime;
    bool walking, running;
    float jumpTime;           // 0보다 크면 신나서 뛰는 중
    float facing = 1f;
    float incoming;           // 지금 날아오고 있는 먹이의 양
    float eatTime = 99f;      // 마지막으로 먹은 뒤 지난 시간
    float eatMotion = -1f;    // 0 이상이면 먹기 동작 중
    float shakeTime = -1f;    // 0 이상이면 몸 터는 중
    bool released;
    float shakeCost;          // 이번에 털면서 쓰는 먹이
    Mood lastMood;
    float shownFullness;

    // ---- 집어 올리기
    const float LiftHeight = 0.7f;               // Held 클립이 몸을 띄우는 높이
    const float GrabHeight = LiftHeight + 2.4f;  // 발밑에서 손가락(잡힌 털 끝)까지
    const float LandDuration = 0.4f;
    const int CarryOrder = 3000;                 // 들려 있는 동안은 목장의 모든 것보다 앞에

    public bool Held { get; private set; }
    public Vector2 Spot => spot;
    Vector2 home;                    // 마지막으로 내려놓은 자리
    Vector2 heldAt, carryTo;         // 들려 있는 동안의 위치와 목표 (월드, 발밑 기준)
    Vector2 landing, shownLanding;   // 내려놓일 자리. 그림자로 보여 줌
    float swing, swingSpeed;         // 잡힌 곳을 중심으로 흔들리는 각도
    float dropTime, dropLength;      // dropLength가 0보다 크면 떨어지는 중
    float landTime = 99f;            // 땅에 닿은 뒤 지난 시간
    bool Airborne => Held || dropLength > 0f;

    // ---- 놀이 기구
    Playground toy;                  // 타고 있거나 타러 가는 중인 기구
    float playTime = -1f;            // 0 이상이면 노는 중
    float nextNote;
    Vector2? comeBack;               // 다 놀고 돌아갈 자리. 없으면 기구 옆에 내림
    public bool Playing => toy != null;
    public bool CanPlay => !Held && !Playing;

    public SheepRecord Record { get; private set; }

    public void Init(Farm farm, SheepRecord record, Vector2 startSpot)
    {
        this.farm = farm;
        Record = record;
        spot = goal = home = startSpot;
        facing = startSpot.x < 0f ? 1f : -1f;
        waitTime = Random.Range(0.5f, 2f);

        shadow = Farm.NewSprite("Shadow", transform, "shadow", -2000);
        rig = Instantiate(Resources.Load<GameObject>("Sheep"), transform).GetComponent<SheepRig>();
        rig.SetWoolColor(record.Data.wool);
        rig.WoolPopped += ReleaseWool;
        lastMood = record.mood;

        bar = new WorldBar("Hunger Bar", transform, 1.5f, 0.26f, Color.white);
        bar.Root.transform.localPosition = new Vector3(0f, 2.55f, 0f);
        bubble = Farm.NewSprite("Bubble", transform, "bubble", 0);
        bubble.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        bubbleIcon = Farm.NewSprite("Icon", bubble.transform, "crop_strawberry", 0);
        bubbleIcon.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        bubbleIcon.transform.localScale = Vector3.one * 0.6f;
        cloud = Farm.NewSprite("Gloomy Cloud", transform, "mood_gloomy", 0);
        cloud.enabled = false;
        Farm.MarkOnly(bubble.gameObject);
        Farm.MarkOnly(cloud.gameObject);
    }

    /// 공방에서 돌아오면 애니메이터가 처음 상태로 되돌아가 있으므로 동작을 다시 맞춤
    void OnEnable()
    {
        if (rig != null) rig.Play(SheepMotion.Idle, 0f, true);
    }

    /// 놀다가 공방이나 쉼터로 가면 자리를 비움
    void OnDisable()
    {
        if (toy == null) return;
        LeaveToy();
        dropLength = 0f;
        spot = goal = home;
    }

    /// 털 하나의 골드. 레벨이 오를수록 많아짐. 5.5골드라면 5와 6이 반반씩 나와 평균이 맞음
    int GoldPerPuff => Mathf.FloorToInt(Game.I.Config.goldPerPuff * (1f + Game.I.State.Sheep.WoolBonus(Record.level)) + Random.value * 0.999f);

    /// 먹이가 날아오기 시작했음을 알림 (다른 밭의 먹이가 한 마리에게 몰리지 않도록)
    public void Reserve(float food) => incoming += food;

    public void Eat(float food, bool mealFinished)
    {
        incoming = Mathf.Max(0f, incoming - food);
        Fullness += food;
        eatTime = 0f;
        if (eatMotion < 0f && !Held && !Playing) eatMotion = 0f;
        Game.I.Sfx.Play(Sfx.Clip.Munch, Random.Range(0.9f, 1.2f), 0.35f);
        if (mealFinished)
        {
            Game.I.State.Quest.Report(QuestKind.Feed, 1);
            Game.I.Fx.Heart((Vector2)transform.position + new Vector2(0f, 2f));
        }
    }

    void Update()
    {
        eatTime += Time.deltaTime;
        landTime += Time.deltaTime;
        walking = false;

        if (Held) UpdateHeld();
        else if (dropLength > 0f) UpdateDrop();
        else if (playTime >= 0f) UpdatePlay();
        else if (shakeTime >= 0f) UpdateShake();
        else if (Fullness >= Need - 0.01f && eatTime > EatDuration + 0.1f) StartShake();
        else if (eatMotion >= 0f)
        {
            eatMotion += MotionDelta;
            // 한 번 다 씹었을 때 그 사이 더 먹은 게 있으면 한 번 더 씹기
            if (eatMotion >= EatClip) eatMotion = eatTime < EatClip * 0.5f ? 0f : -1f;
        }
        else if (jumpTime > 0f) jumpTime -= MotionDelta;
        else if (incoming <= 0f) Wander(); // 먹이를 기다리는 동안은 제자리에

        var mood = Record.mood;
        if (mood == Mood.Happy && lastMood != Mood.Happy)
            for (int i = 0; i < 3; i++) Game.I.Fx.Heart((Vector2)transform.position + new Vector2((i - 1) * 0.7f, 2f));
        lastMood = mood;

        ChooseMotion();
        Draw();
    }

    void ChooseMotion()
    {
        if (dropLength > 0f) return; // 내려놓을 때 이미 동작을 골랐음
        var motion = Held ? SheepMotion.Held
            : shakeTime >= 0f ? SheepMotion.Shake
            : eatMotion >= 0f ? SheepMotion.Eat
            : jumpTime > 0f ? SheepMotion.Jump
            : walking ? (running ? SheepMotion.Run : SheepMotion.Walk)
            : SheepMotion.Idle;
        rig.Speed = motion == SheepMotion.Shake ? ShakeSpeed : 1f;
        rig.Play(motion);
    }

    void Wander()
    {
        if (waitTime > 0f) { waitTime -= Time.deltaTime; return; }

        var to = goal - spot;
        // 목초지 좌표는 가로가 세로의 2배이므로 걷는 속도를 맞춰 줌
        float step = Game.I.Config.sheepSpeed * (running ? RunSpeed : 1f) * MotionDelta / new Vector2(to.normalized.x * 4.1f, to.normalized.y * 2.05f).magnitude;
        if (to.magnitude < 0.01f || step >= to.magnitude)
        {
            spot = goal;
            goal = PickGoal();
            waitTime = Random.Range(1f, 3f);
            running = Random.value < 0.3f;                          // 가끔은 달려감
            if (Random.value < 0.35f) jumpTime = JumpClip * Random.Range(1, 3); // 가끔 신나서 펄쩍펄쩍
            return;
        }
        spot += to.normalized * step;
        walking = true;
        if (Mathf.Abs(to.x) > 0.02f) facing = Mathf.Sign(to.x);
    }

    /// 다른 양과 겹치지 않는 빈자리를 고름 (없으면 그나마 가장 먼 자리)
    Vector2 PickGoal()
    {
        var best = spot;
        float bestDistance = -1f;
        for (int tries = 0; tries < 12; tries++)
        {
            Vector2 p;
            if (Mathf.Abs(home.x) + Mathf.Abs(home.y) <= Farm.PastureInside)
            {
                p = new Vector2(Random.Range(-0.62f, 0.62f), Random.Range(-0.6f, 0.4f));
                if (Mathf.Abs(p.x) + Mathf.Abs(p.y) > 0.64f) continue;
            }
            else
            {
                // 울타리 밖에 내려놓은 양은 그 자리 근처에서만 돌아다님
                p = home + Random.insideUnitCircle * 0.25f;
                if (!PathClear(p)) continue;
            }
            float distance = 9f;
            foreach (var other in farm.Flock)
                if (other != this) distance = Mathf.Min(distance, Mathf.Min((other.goal - p).magnitude, (other.spot - p).magnitude));
            if (distance > 0.7f) return p;
            if (distance > bestDistance) { best = p; bestDistance = distance; }
        }
        return best;
    }

    // ---------------------------------------------------------------- 집어 올리기

    /// 손가락(월드 좌표)이 양의 몸 위인지
    public bool Contains(Vector2 world)
        => (world - (Vector2)transform.position - new Vector2(0f, 1.15f)).magnitude < 1.2f;

    public void PickUp()
    {
        StopMotions();
        LeaveToy();
        Held = true;
        heldAt = carryTo = landing = shownLanding = transform.localPosition;
        swing = swingSpeed = 0f;
        Game.I.Sfx.Play(Sfx.Clip.Harvest, 1.5f);
    }

    void StopMotions()
    {
        ReleaseWool(); // 털던 중이었다면 나올 털은 잃어버리지 않도록 먼저 내보냄
        shakeTime = eatMotion = -1f;
        jumpTime = dropLength = 0f;
        running = false;
        landTime = 99f;
    }

    /// 손가락이 잡힌 털 끝에 오도록 따라감
    public void Carry(Vector2 finger) => carryTo = finger - new Vector2(0f, GrabHeight);

    public void Drop()
    {
        if (!Held) return;
        // 놀이 기구 위에서 놓으면 태움
        var target = farm.PlaygroundAt(heldAt) ?? farm.PlaygroundAt(heldAt + new Vector2(0f, 1f));
        Held = false;
        if (target != null)
        {
            if (target.Rider == null) { GoPlay(target, false); return; }
            Game.I.Hud.Toast("다른 양이 놀고 있어요. 조금만 기다려 주세요!");
        }
        HopTo(farm.LandingSpot(heldAt, this));
        spot = goal = home = farm.PastureSpot(landing);
    }

    /// heldAt에서 to까지 포물선으로 뛰어감
    void HopTo(Vector2 to)
    {
        landing = to;
        dropTime = 0f;
        dropLength = 0.16f + (landing - heldAt).magnitude * 0.06f; // 먼 자리로 비켜 갈수록 오래
        rig.Speed = 1f;
        rig.Play(SheepMotion.Idle, dropLength);
    }

    // ---------------------------------------------------------------- 놀이 기구

    /// 놀이 기구로 폴짝 뛰어가서 놂. back이면 다 놀고 지내던 자리로 돌아감
    public bool GoPlay(Playground target, bool back)
    {
        if (!CanPlay || !target.TryReserve(this)) return false;
        StopMotions();
        toy = target;
        comeBack = back ? home : (Vector2?)null;
        heldAt = shownLanding = transform.localPosition;
        swing = 0f;
        HopTo(toy.Seat);
        Game.I.Sfx.Play(Sfx.Clip.Harvest, 1.4f);
        return true;
    }

    void StartPlay()
    {
        playTime = nextNote = 0f;
        toy.StartRide();
        facing = 1f;
        Game.I.Sfx.Play(Sfx.Clip.Poof, 1.5f, 0.3f);
    }

    void UpdatePlay()
    {
        playTime += Time.deltaTime;
        if (playTime > nextNote)
        {
            nextNote = playTime + 1.1f;
            Game.I.Fx.Heart((Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f), 2f));
        }
        if (playTime < toy.Data.playSeconds) return;

        var from = toy;
        Record.moodBoostUntil = Mathf.Max(Record.moodBoostUntil, Game.I.State.Sky.Clock + from.Data.happySeconds);
        Game.I.Fx.Sparkles((Vector2)transform.position + new Vector2(0f, 1.2f), 10, 120f);
        Game.I.Sfx.Play(Sfx.Clip.Fanfare, 1.4f, 0.3f);
        Game.I.Hud.Toast($"{Korean.With(Record.name, "이", "가")} {from.Data.name}에서 놀고 기분이 좋아졌어요!");
        heldAt = shownLanding = transform.localPosition;
        swing = 0f;
        LeaveToy();
        HopTo(farm.LandingSpot(comeBack.HasValue ? farm.PasturePoint(comeBack.Value) : from.Foot + new Vector2(0f, -TileGrid.Height / 2f * from.Size), this));
        spot = goal = home = farm.PastureSpot(landing);
    }

    void LeaveToy()
    {
        if (toy != null) toy.Leave();
        toy = null;
        playTime = -1f;
    }

    /// 지금 자리에서 p까지 곧장 걸어가는 동안 밭이나 소품을 밟지 않는지
    bool PathClear(Vector2 p)
    {
        for (int i = 1; i <= 8; i++)
            if (!farm.CanStand(farm.PasturePoint(Vector2.Lerp(spot, p, i / 8f)))) return false;
        return true;
    }

    /// 서 있던 자리에 밭이 놓이면 가까운 빈자리로 걸어감
    public void StepAside()
    {
        if (Airborne || Playing) return;
        goal = home = farm.PastureSpot(farm.LandingSpot(transform.position, this));
        waitTime = 0f;
    }

    void UpdateHeld()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        var before = heldAt;
        heldAt = Vector2.Lerp(heldAt, carryTo, 1f - Mathf.Exp(-18f * dt));
        spot = farm.PastureSpot(heldAt);

        // 끌려가는 반대쪽으로 몸이 처지고, 멈추면 추처럼 흔들리다 잦아듦
        float pull = dt > 0f ? Mathf.Clamp((heldAt.x - before.x) / dt * -4f, -35f, 35f) : 0f;
        swingSpeed += ((pull - swing) * 110f - swingSpeed * 8f) * dt;
        swing += swingSpeed * dt;

        landing = farm.LandingSpot(heldAt, this);
        shownLanding = Vector2.Lerp(shownLanding, landing, 1f - Mathf.Exp(-20f * dt));
    }

    void UpdateDrop()
    {
        dropTime += Time.deltaTime;
        if (toy != null) landing = toy.Seat; // 기구가 흔들리거나 옮겨져도 앉을 자리로
        swing = Mathf.Lerp(swing, 0f, dropTime / dropLength);
        shownLanding = landing;
        if (dropTime < dropLength) return;
        dropLength = 0f;
        swing = 0f;
        if (toy != null) { StartPlay(); return; }
        landTime = 0f;
        waitTime = Random.Range(0.8f, 1.6f);
        Game.I.Sfx.Play(Sfx.Clip.Poof, 1.4f, 0.3f);
    }

    // ---------------------------------------------------------------- 털기

    void StartShake()
    {
        shakeTime = 0f;
        released = false;
        shakeCost = Need;
        eatMotion = -1f;
        jumpTime = 0f;
    }

    void UpdateShake()
    {
        shakeTime += MotionDelta;
        if (shakeTime < ShakeDuration) return;
        ReleaseWool(); // 혹시 클립의 이벤트가 지워졌더라도 털은 반드시 나오도록
        shakeTime = -1f;
        waitTime = Random.Range(0.3f, 1f);
    }

    /// 털기 클립에서 뿅 뛰는 순간 불림. 털은 골드가 되고, 함께 나온 부산물은 인벤토리로
    void ReleaseWool()
    {
        if (released || shakeTime < 0f) return;
        released = true;
        Fullness = Mathf.Max(0f, Fullness - shakeCost);
        var config = Game.I.Config;
        Game.I.Sfx.Play(Sfx.Clip.Poof);
        var from = (Vector2)transform.position + new Vector2(0f, 1.2f);
        for (int i = 0; i < config.puffsPerShake; i++)
            Game.I.Fx.PuffToCoin(from + new Vector2(Random.Range(-0.6f, 0.6f), 0f), GoldPerPuff, i * 0.06f);

        var item = config.Item(config.AttributeOf(Record.attribute).toppingId);
        int count = Game.I.State.Sheep.RollDrops(Record);
        Game.I.State.Items.Add(item.id, count);
        Game.I.Fx.ItemFly(item.sprite, item.name, count, from, 0.1f);
    }

    void Draw()
    {
        float hop = 0f;
        if (Held) transform.localPosition = heldAt;
        else if (dropLength > 0f)
        {
            float t = dropTime / dropLength;
            transform.localPosition = Vector2.Lerp(heldAt, landing, t);
            hop = (landing - heldAt).magnitude * 0.25f * 4f * t * (1f - t); // 멀리 비켜 갈 때는 폴짝
        }
        else if (playTime >= 0f)
        {
            transform.localPosition = toy.Seat;
            swing = toy.SeatAngle;
        }
        else transform.localPosition = farm.PasturePoint(spot);
        int order = Airborne ? CarryOrder : playTime >= 0f ? toy.SeatOrder : Farm.OrderFor(transform.position.y);
        rig.SortingOrder = order;

        // 먹은 직후: 1.2배로 빵빵 → 출렁이며 복귀 (배가 부푸는 느낌이라 클립과 별개로 겹쳐서 적용)
        var scale = Vector2.one;
        if (eatTime < EatDuration)
        {
            float t = eatTime / EatDuration;
            float puff = Game.I.Config.eatPuffScale - 1f;
            float grow = Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI) * puff;
            float wobble = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.1f;
            scale = new Vector2(1f + grow + wobble, 1f + grow - wobble);
        }
        if (landTime < LandDuration)
        {
            float t = landTime / LandDuration;
            float squash = Mathf.Cos(t * Mathf.PI * 3f) * (1f - t) * 0.16f; // 털썩! 하고 납작해졌다가 출렁
            scale = Vector2.Scale(scale, new Vector2(1f + squash, 1f - squash));
        }
        rig.transform.localScale = new Vector3(scale.x * facing, scale.y, 1f);
        // 들려 있을 때는 발밑이 아니라 잡힌 털 끝을 중심으로 회전
        var turn = Quaternion.Euler(0f, 0f, swing);
        var grab = new Vector3(0f, playTime >= 0f ? 0f : GrabHeight, 0f);
        rig.transform.localRotation = turn;
        rig.transform.localPosition = grab - turn * grab + new Vector3(0f, hop, 0f);

        // 높이 뛸수록 그림자는 작고 옅게
        shadow.enabled = playTime < 0f;
        float air = Mathf.Clamp01(rig.Lift / 1.2f);
        shadow.transform.localScale = new Vector3(1.05f * scale.x * (1f - air * 0.4f), 0.75f * (1f - air * 0.4f), 1f);
        var ground = Airborne ? shownLanding - (Vector2)transform.localPosition : Vector2.zero;
        shadow.transform.localPosition = new Vector3(ground.x, ground.y + 0.08f, 0f);

        shownFullness = Mathf.MoveTowards(shownFullness, Mathf.Min(Need, Fullness), 260f * Time.deltaTime);
        float ratio = shownFullness / Need;
        bar.Color = Color.Lerp(new Color(1f, 0.65f, 0.4f), new Color(0.62f, 0.9f, 0.5f), ratio);
        bar.Set(ratio, order + 1500);
        bar.Root.SetActive(!Airborne && !Playing);

        // 배고프면 말풍선
        bool hungry = ExpectedFullness < Need * 0.5f && shakeTime < 0f && eatTime > 1.2f && !Airborne && !Playing;
        bubble.gameObject.SetActive(hungry);
        if (hungry)
        {
            bubble.transform.localPosition = new Vector3(0f, 2.7f + Mathf.Sin(Time.time * 3f) * 0.05f, 0f);
            bubble.sortingOrder = order + 1510;
            bubbleIcon.sortingOrder = order + 1511;
        }

        // 싫어하는 날씨면 머리 옆에 작은 먹구름
        cloud.enabled = Record.mood == Mood.Gloomy && !Airborne && !Playing;
        cloud.transform.localPosition = new Vector3(1.05f + Mathf.Sin(Time.time * 1.3f) * 0.06f, 2.95f + Mathf.Sin(Time.time * 2.1f) * 0.05f, 0f);
        cloud.sortingOrder = order + 1512;
    }
}
