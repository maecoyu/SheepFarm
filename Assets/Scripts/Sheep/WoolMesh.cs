using UnityEngine;

/// 솜사탕 털을 둥실둥실하게 만드는 그림.
/// 그림을 잘게 나눈 그물(메시)로 그려서 세 가지를 합칩니다.
///  1. 둥실거림: 털 덩어리들이 번갈아 부풀었다 가라앉음
///  2. 출렁임: 몸이 움직이면 가장자리 털이 한 박자 늦게 따라옴 (스프링)
///  3. 애니메이션 클립이 직접 조절하는 값: ripple, puff, sway, pull
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WoolMesh : MonoBehaviour
{
    const int Grid = 18;

    public Sprite sprite;
    public Color color = Color.white;

    [Header("털 느낌 조절")]
    [Tooltip("가만히 있을 때 둥실거리는 크기 (0이면 멈춤)")]
    public float floatAmount = 0.032f;
    [Tooltip("둥실거리는 빠르기")]
    public float floatSpeed = 1f;
    [Tooltip("몸이 움직일 때 털이 늦게 따라오며 출렁이는 정도")]
    public float bounce = 1f;
    [Tooltip("출렁임이 원래 자리로 돌아오는 힘. 클수록 탱탱함")]
    public float stiffness = 170f;
    [Tooltip("출렁임이 잦아드는 정도. 작을수록 오래 출렁임")]
    public float damping = 8f;

    [Header("애니메이션 클립이 조절하는 값")]
    [Tooltip("둥실거림 배율")]
    public float ripple = 1f;
    [Tooltip("털 전체가 부푸는 정도 (0.1 = 10%)")]
    public float puff;
    [Tooltip("위쪽 털과 아래쪽 털이 반대로 쏠리는 정도 (몸 털기)")]
    public float sway;
    [Tooltip("털 전체가 잡혀서 위로 당겨지는 정도 (들어 올려졌을 때)")]
    public float pull;

    // SheepRig가 정해 주는 양 전체의 배율
    [System.NonSerialized] public float floatScale = 1f, bounceScale = 1f;

    Mesh mesh;
    Vector3[] rest, vertices;
    float[] edge, angle, height; // 정점별: 가장자리일수록 1 / 중심에서 본 각도 / 아래 -1 ~ 위 1
    Color[] colors;
    Vector3 center;
    Vector2 half;
    float time;
    Vector3 follower, velocity;
    bool hasFollower;
    MaterialPropertyBlock block;

    void OnEnable()
    {
        Build();
        hasFollower = false;
        time = Application.isPlaying ? Random.Range(0f, 20f) : 0f; // 양마다 다르게 둥실거리도록
        Deform(Vector3.zero);
    }

    void OnDisable()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        mesh = null;
    }

    /// 애니메이션 창에서 미리보기로 값을 바꿀 때 Unity가 불러 줌
    void OnDidApplyAnimationProperties()
    {
        if (!Application.isPlaying) Deform(Vector3.zero);
    }

    void Build()
    {
        if (sprite == null) return;
        var rect = sprite.rect;
        float ppu = sprite.pixelsPerUnit;
        var min = -sprite.pivot / ppu;
        var size = rect.size / ppu;
        half = size / 2f;
        center = min + half;

        int side = Grid + 1, count = side * side;
        rest = new Vector3[count];
        vertices = new Vector3[count];
        edge = new float[count];
        angle = new float[count];
        height = new float[count];
        colors = new Color[count];
        var uv = new Vector2[count];
        var triangles = new int[Grid * Grid * 6];

        for (int y = 0, i = 0; y < side; y++)
        for (int x = 0; x < side; x++, i++)
        {
            float u = x / (float)Grid, v = y / (float)Grid;
            rest[i] = new Vector3(min.x + size.x * u, min.y + size.y * v, 0f);
            uv[i] = new Vector2((rect.x + rect.width * u) / sprite.texture.width, (rect.y + rect.height * v) / sprite.texture.height);
            float nx = u * 2f - 1f, ny = v * 2f - 1f;
            float r = Mathf.Clamp01((Mathf.Sqrt(nx * nx + ny * ny) - 0.25f) / 0.7f);
            edge[i] = r * r * (3f - 2f * r);
            angle[i] = Mathf.Atan2(ny, nx);
            height[i] = ny;
        }
        for (int y = 0, t = 0; y < Grid; y++)
        for (int x = 0; x < Grid; x++, t += 6)
        {
            int a = y * side + x;
            triangles[t] = a; triangles[t + 1] = a + side; triangles[t + 2] = a + 1;
            triangles[t + 3] = a + 1; triangles[t + 4] = a + side; triangles[t + 5] = a + side + 1;
        }

        mesh = new Mesh { name = "Wool", hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        mesh.vertices = rest;
        mesh.uv = uv;
        mesh.triangles = triangles;
        // 털이 부풀어도 화면 밖으로 잘못 판정되지 않도록 넉넉하게
        mesh.bounds = new Bounds(center, new Vector3(size.x * 1.8f, size.y * 1.8f, 1f));
        GetComponent<MeshFilter>().sharedMesh = mesh;

        block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", sprite.texture);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    void LateUpdate()
    {
        if (mesh == null) return;
        if (!Application.isPlaying) { Deform(Vector3.zero); return; }
        time += Time.deltaTime * floatSpeed;
        Deform(Follow(Time.deltaTime));
    }

    /// 몸 중심을 스프링으로 따라가는 점과의 차이 = 털이 늦게 따라오는 만큼
    Vector3 Follow(float dt)
    {
        var target = transform.TransformPoint(center);
        float size = Mathf.Max(half.x, half.y);
        if (!hasFollower || (target - follower).magnitude > size * 3f)
        {
            follower = target;
            velocity = Vector3.zero;
            hasFollower = true;
        }
        // 화면이 끊겨도 스프링이 튀지 않도록 잘게 나눠 계산
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 12);
        float h = Mathf.Min(dt, 0.1f) / steps;
        for (int i = 0; i < steps; i++)
        {
            velocity += ((target - follower) * stiffness - velocity * damping) * h;
            follower += velocity * h;
        }
        var lag = transform.InverseTransformVector(follower - target) * (0.5f * bounce * bounceScale);
        return Vector3.ClampMagnitude(lag, size * 0.16f);
    }

    void Deform(Vector3 lag)
    {
        if (mesh == null) return;
        float amount = floatAmount * floatScale * ripple;
        // SpriteRenderer와 달리 메시의 색은 Unity가 색 공간을 맞춰 주지 않으므로 직접 변환
        var tint = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        for (int i = 0; i < rest.Length; i++)
        {
            float a = angle[i];
            float wave = Mathf.Sin(a * 3f + time * 2.6f) * 0.55f
                       + Mathf.Sin(a * 5f - time * 3.4f + 1f) * 0.4f
                       + Mathf.Sin(a * 2f + time * 1.7f) * 0.35f;
            float grow = 1f + edge[i] * (amount * wave + puff);
            var p = center + (rest[i] - center) * grow;
            // 배 쪽은 다리가 받치고 있으므로 위쪽 털보다 덜 출렁이게 (다리를 덮지 않도록)
            p.x += lag.x * edge[i];
            p.y += lag.y * edge[i] * (0.6f + 0.4f * height[i]);
            p.x += sway * half.y * 0.16f * height[i];
            if (pull != 0f)
            {
                // 털 전체가 배에서 등까지 고르게 늘어나고, 등 가운데만 살짝 더 올라감
                float up = (height[i] + 1f) / 2f;
                float side = (rest[i].x - center.x) / half.x * 1.3f;
                p.y += pull * half.y * (0.15f * up + 0.09f * up * up * Mathf.Exp(-side * side));
                p.x -= pull * 0.1f * up * (rest[i].x - center.x);
            }
            vertices[i] = p;
            colors[i] = tint;
        }
        mesh.vertices = vertices;
        mesh.colors = colors;
    }
}
