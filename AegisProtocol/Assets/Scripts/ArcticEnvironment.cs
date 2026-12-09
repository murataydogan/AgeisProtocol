using UnityEngine;
using UnityEngine.Rendering;

public sealed class ArcticEnvironment : MonoBehaviour
{
    const int SnowCount = 84;
    const int PortalCount = 14;
    const int CoreCount = 12;
    const int QuadCount = SnowCount + PortalCount + CoreCount + 3;

    readonly Vector4[] flakes = new Vector4[SnowCount];
    readonly Vector3[] vertices = new Vector3[QuadCount * 4];
    readonly Color[] colors = new Color[QuadCount * 4];
    Mesh mesh;
    Transform view;
    Transform portal;
    Transform gate;
    Light gateLight;
    Transform core;
    Matrix4x4 worldToLocal;
    float nextUpdate;
    int quad;

    public static GameObject Spawn(string asset, Transform parent, Vector3 position)
    {
        GameObject prefab = Resources.Load<GameObject>("Environment/" + asset);
        if (prefab == null) return null;
        GameObject instance = Instantiate(prefab, position, Quaternion.identity);
        instance.transform.SetParent(parent, true);
        return instance;
    }

    public static void Create(Transform parent, int width, int height, Transform portal, Transform gate, Transform core)
    {
        Spawn("FrozenPerimeter", parent, Vector3.zero);
        Material material = Resources.Load<Material>("Environment/SnowAndEnergy");
        Camera camera = Camera.main;
        if (material == null || camera == null) return;

        var particles = new GameObject("Snow and energy");
        particles.transform.SetParent(parent, false);
        var environment = particles.AddComponent<ArcticEnvironment>();
        environment.Initialize(camera.transform, width, height, portal, gate, core, material);
    }

    void Initialize(Transform camera, int width, int height, Transform portalAnchor, Transform gateAnchor,
        Transform coreAnchor, Material material)
    {
        view = camera;
        portal = portalAnchor;
        gate = gateAnchor;
        gateLight = gateAnchor.GetComponentInChildren<Light>();
        core = coreAnchor;
        int[] indices = new int[QuadCount * 6];
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < QuadCount; i++)
        {
            int vertex = i * 4;
            int index = i * 6;
            indices[index] = vertex;
            indices[index + 1] = vertex + 1;
            indices[index + 2] = vertex + 2;
            indices[index + 3] = vertex;
            indices[index + 4] = vertex + 2;
            indices[index + 5] = vertex + 3;
            uv[vertex] = Vector2.zero;
            uv[vertex + 1] = Vector2.up;
            uv[vertex + 2] = Vector2.one;
            uv[vertex + 3] = Vector2.right;
        }
        var random = new System.Random(731);
        for (int i = 0; i < SnowCount; i++)
        {
            flakes[i] = new Vector4((float)random.NextDouble() * (width + 6) - 3,
                (float)random.NextDouble() * (height + 5) - 2.5f,
                (float)random.NextDouble(), (float)random.NextDouble());
        }
        mesh = new Mesh { name = "Snow and energy quads" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.SetTriangles(indices, 0, false);
        mesh.bounds = new Bounds(transform.InverseTransformPoint(new Vector3(width / 2f, 2.5f, height / 2f)),
            new Vector3(width + 12f, 7f, height + 12f));
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void LateUpdate()
    {
        if (view == null || Time.unscaledTime < nextUpdate) return;
        float time = Time.unscaledTime;
        nextUpdate = time + 1f / 30f;
        worldToLocal = transform.worldToLocalMatrix;
        quad = 0;
        Color violet = ArcticTerrain.Pigment(0x9B4DFF);
        Color amber = ArcticTerrain.Pigment(0xF59E0B);
        Color white = ArcticTerrain.Pigment(0xE2E8F0);
        float portalPulse = Mathf.Sin(time * 2.2f);
        float gateIntensity = gateLight != null ? gateLight.intensity : 0.25f;
        Glow(portal.position, 1.28f + portalPulse * 0.07f, violet, 0.22f + portalPulse * 0.05f);
        Glow(gate.position, 0.92f, ArcticTerrain.Pigment(0xE03A3A), 0.06f + gateIntensity * 0.12f);
        Glow(core.position, 1.85f, amber, 0.30f + 0.065f * Mathf.Sin(Time.time * 1.8f));

        for (int i = 0; i < PortalCount; i++)
        {
            float phase = time * (0.8f + (i % 3) * 0.19f) + i * 2.4f;
            float radius = 0.48f + (i % 4) * 0.11f;
            Vector3 offset = new Vector3(Mathf.Sin(phase * 1.3f) * 0.24f,
                Mathf.Cos(phase) * radius, Mathf.Sin(phase) * radius);
            Billboard(portal.position + offset, 0.044f + (i % 3) * 0.012f, violet, 0.65f + portalPulse * 0.12f);
        }
        for (int i = 0; i < CoreCount; i++)
        {
            float age = Mathf.Repeat(time * 0.56f + i * 0.618f, 1f);
            float phase = time * 1.22f + i * 2.4f;
            float radius = 0.34f + age * 0.41f;
            Vector3 offset = new Vector3(radius * Mathf.Cos(phase), age * 1.35f - 0.48f,
                radius * Mathf.Sin(phase));
            Billboard(core.position + offset, 0.048f, amber, 0.77f * Mathf.Sin(age * Mathf.PI));
        }
        foreach (Vector4 flake in flakes)
        {
            float age = Mathf.Repeat(flake.z - time * (0.12f + flake.w * 0.10f), 1f);
            Vector3 center = new Vector3(flake.x + 0.6f * Mathf.Sin(flake.z * 19f + time * 0.42f),
                0.3f + age * 4.6f, flake.y + 0.35f * Mathf.Cos(flake.w * 13f + time * 0.34f));
            Billboard(center, 0.029f + flake.w * 0.025f, white,
                0.45f * Mathf.Sin(age * Mathf.PI));
        }
        mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
        mesh.SetColors(colors, 0, colors.Length, MeshUpdateFlags.DontRecalculateBounds);
    }

    void Glow(Vector3 position, float radius, Color color, float opacity)
    {
        position.y = 0.014f;
        WriteQuad(position, Vector3.right * radius, Vector3.forward * radius, color, opacity);
    }

    void Billboard(Vector3 position, float size, Color color, float opacity)
    {
        WriteQuad(position, view.right * size, view.up * size, color, opacity);
    }

    void WriteQuad(Vector3 center, Vector3 right, Vector3 up, Color color, float opacity)
    {
        int first = quad++ * 4;
        vertices[first] = worldToLocal.MultiplyPoint3x4(center - right - up);
        vertices[first + 1] = worldToLocal.MultiplyPoint3x4(center - right + up);
        vertices[first + 2] = worldToLocal.MultiplyPoint3x4(center + right + up);
        vertices[first + 3] = worldToLocal.MultiplyPoint3x4(center + right - up);
        color.a = opacity;
        for (int i = 0; i < 4; i++) colors[first + i] = color;
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
