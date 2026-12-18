using System.Collections.Generic;
using UnityEngine;

// Modeller: Assets/Resources/Environment/Surroundings/*.fbx (Cenji Low Poly Winter Nature Pack).
public static class ArcticSurroundings
{
    // --- Ayarlar ---
    const bool WithGround = true;                                
    static readonly Color GroundColor = new Color(0.80f, 0.88f, 0.96f);
    const int ObjectCount = 90;                                  
    const float Margin = 2.5f;                                     
    const float ExtentLeft = 16f, ExtentRight = 16f, ExtentBack = 14f, ExtentFront = 2.5f;
    const int Seed = 4242;

    enum Kind { Tree, Rock, Cliff, Snow, Special }

    struct Entry
    {
        public string name; public Kind kind; public float minH, maxH;
        public Entry(string n, Kind k, float a, float b) { name = n; kind = k; minH = a; maxH = b; }
    }

    static readonly Entry[] Entries =
    {
        new Entry("TREE_01_PineLargeSnowy", Kind.Tree, 3.2f, 5.0f),
        new Entry("TREE_02_PineMediumSnowy", Kind.Tree, 2.6f, 4.2f),
        new Entry("TREE_03_PineSmallSnowy", Kind.Tree, 1.8f, 3.0f),
        new Entry("TREE_09_FirLargeSnowy", Kind.Tree, 3.2f, 5.0f),
        new Entry("TREE_10_FirMediumSnowy", Kind.Tree, 2.6f, 4.2f),
        new Entry("TREE_11_FirSmallSnowy", Kind.Tree, 1.8f, 3.0f),
        new Entry("TREE_13_BareLarge", Kind.Tree, 2.4f, 3.6f),
        new Entry("TREE_17_DeadSnowy", Kind.Tree, 2.0f, 3.2f),
        new Entry("ROCK_01_SmallSnowy", Kind.Rock, 0.5f, 0.9f),
        new Entry("ROCK_03_LargeBoulder", Kind.Rock, 0.9f, 1.6f),
        new Entry("ROCK_04_TallBoulder", Kind.Rock, 1.0f, 1.8f),
        new Entry("ROCK_06_FrostedBoulder", Kind.Rock, 0.8f, 1.5f),
        new Entry("ROCK_08_ClusterLarge", Kind.Rock, 0.9f, 1.5f),
        new Entry("ROCK_10_CliffSmall", Kind.Cliff, 1.4f, 2.2f),
        new Entry("ROCK_11_CliffMedium", Kind.Cliff, 1.8f, 2.8f),
        new Entry("ROCK_12_CliffLarge", Kind.Cliff, 2.4f, 3.6f),
        new Entry("ROCK_15_IcyCliffFormation", Kind.Cliff, 2.2f, 3.4f),
        new Entry("SNOW_11_SnowbankMedium", Kind.Snow, 0.35f, 0.7f),
        new Entry("SNOW_12_SnowbankLarge", Kind.Snow, 0.5f, 0.9f),
        new Entry("SNOW_15_HillSmall", Kind.Snow, 0.9f, 1.5f),
        new Entry("SNOW_16_HillMedium", Kind.Snow, 1.3f, 2.0f),
        new Entry("HERO_04_LargeIceArch", Kind.Special, 3.0f, 4.0f),
        new Entry("FROST_03_ClusterLarge", Kind.Special, 0.8f, 1.4f),
    };

    static Material litTemplate;
    static readonly Dictionary<Material, Material> materialCache = new Dictionary<Material, Material>();

    public static void Create(Transform parent, int width, int height, params Vector3[] keepClear)
    {
        var root = new GameObject("Arctic surroundings").transform;
        root.SetParent(parent, false);

        litTemplate = FindLitTemplate();
        materialCache.Clear();

        if (WithGround) CreateGround(root, width, height);

        var random = new System.Random(Seed);
        var placed = new List<Vector3>();
        int attempts = 0;

        while (placed.Count < ObjectCount && attempts < ObjectCount * 60)
        {
            attempts++;
            float x = Lerp(-ExtentLeft, width + ExtentRight, random.NextDouble());
            float z = Lerp(-ExtentFront, height + ExtentBack, random.NextDouble());

            // Harita + kenar boslugunun icine dekor koyma
            float outsideX = Mathf.Max(-Margin - x, x - (width + Margin), 0f);
            float outsideZ = Mathf.Max(-Margin - z, z - (height + Margin), 0f);
            float distOutside = Mathf.Sqrt(outsideX * outsideX + outsideZ * outsideZ);
            if (distOutside <= 0f) continue;

            Entry entry = Pick(random, distOutside);

            // Portal, Kirmizi Kapi ve Cekirdek etrafinda agac/dekor carpmasin
            float landmarkClearance = entry.kind == Kind.Tree ? 4.4f : 3.2f;
            if (TooCloseToAny(keepClear, x, z, landmarkClearance)) continue;

            float spacing = entry.kind == Kind.Tree ? 2.2f : 1.6f;
            if (TooClose(placed, x, z, spacing)) continue;

            GameObject prefab = Resources.Load<GameObject>("Environment/Surroundings/" + entry.name);
            if (prefab == null) continue;

            // Haritaya yakin olanlar kucuk (gorus acisini kapatmasin), uzaktakiler buyuk
            float t = Mathf.Clamp01(distOutside / 12f);
            float targetHeight = Mathf.Lerp(entry.minH, entry.maxH, Mathf.Lerp(0.15f, 1f, t) * (float)(0.6 + 0.4 * random.NextDouble()));

            if (Place(prefab, root, x, z, targetHeight, (float)random.NextDouble() * 360f))
                placed.Add(new Vector3(x, 0f, z));
        }
    }

    static Entry Pick(System.Random random, float distOutside)
    {
        double roll = random.NextDouble();
        Kind kind;
        if (roll < 0.55) kind = Kind.Tree;
        else if (roll < 0.75) kind = Kind.Rock;
        else if (roll < 0.87) kind = Kind.Cliff;
        else if (roll < 0.97) kind = Kind.Snow;
        else kind = Kind.Special;

        // Buyuk uçurum ve kemer sadece uzakta
        if ((kind == Kind.Cliff || kind == Kind.Special) && distOutside < 5f) kind = Kind.Rock;

        var options = new List<Entry>();
        foreach (var e in Entries) if (e.kind == kind) options.Add(e);
        return options[random.Next(options.Count)];
    }

    static bool Place(GameObject prefab, Transform parent, float x, float z, float targetHeight, float yaw)
    {
        GameObject instance = Object.Instantiate(prefab, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), parent);
        foreach (var collider in instance.GetComponentsInChildren<Collider>()) Object.Destroy(collider);

        var renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Object.Destroy(instance); return false; }

        FixMaterials(renderers);

        Bounds bounds = Combine(renderers);
        if (bounds.size.y < 0.0001f) { Object.Destroy(instance); return false; }

        float scale = targetHeight / bounds.size.y;
        instance.transform.localScale = Vector3.one * scale;

        // Olceklenmis haliyle zemine otur, tabani (x,z) uzerine ortala
        bounds = Combine(renderers);
        Vector3 offset = new Vector3(x - bounds.center.x, -bounds.min.y, z - bounds.center.z);
        instance.transform.position += offset;
        return true;
    }

    static Bounds Combine(Renderer[] renderers)
    {
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // FBX materyalleri URP disi shader ile gelirse (pembe gorunur) URP Lit'e cevir, rengi koru.
    static void FixMaterials(Renderer[] renderers)
    {
        foreach (var r in renderers)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = Convert(mats[i]);
            r.sharedMaterials = mats;
        }
    }

    static Material Convert(Material original)
    {
        if (original == null || litTemplate == null) return original;
        if (original.shader != null && original.shader.name.StartsWith("Universal Render Pipeline")) return original;
        if (materialCache.TryGetValue(original, out Material cached)) return cached;

        var copy = new Material(litTemplate) { name = original.name + " (arctic)" };
        Color color = Color.white;
        if (original.HasProperty("_BaseColor")) color = original.GetColor("_BaseColor");
        else if (original.HasProperty("_Color")) color = original.GetColor("_Color");
        copy.color = color;
        if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", color);
        if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", 0.08f);
        if (copy.HasProperty("_Metallic")) copy.SetFloat("_Metallic", 0f);

        Texture tex = original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
        if (tex != null) copy.mainTexture = tex;

        materialCache[original] = copy;
        return copy;
    }

    static void CreateGround(Transform parent, int width, int height)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Snow ground";
        Object.Destroy(ground.GetComponent<Collider>());
        ground.transform.SetParent(parent, false);

        float w = width + ExtentLeft + ExtentRight + 30f;
        float h = height + ExtentBack + ExtentFront + 40f;
        ground.transform.position = new Vector3(width / 2f, -0.06f, height / 2f + (ExtentBack - ExtentFront) / 2f);
        ground.transform.localScale = new Vector3(w / 10f, 1f, h / 10f); // Plane = 10x10 birim

        var renderer = ground.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (litTemplate != null)
        {
            var material = new Material(litTemplate) { name = "Snow ground" };
            material.color = GroundColor;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", GroundColor);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
            renderer.sharedMaterial = material;
        }
    }

    static Material FindLitTemplate()
    {
        var probe = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Material shared = probe.GetComponent<Renderer>().sharedMaterial;
        Object.Destroy(probe);
        return shared;
    }

    static bool TooCloseToAny(Vector3[] points, float x, float z, float clearance)
    {
        if (points == null) return false;
        float sq = clearance * clearance;
        for (int i = 0; i < points.Length; i++)
        {
            float dx = points[i].x - x, dz = points[i].z - z;
            if (dx * dx + dz * dz < sq) return true;
        }
        return false;
    }

    static bool TooClose(List<Vector3> placed, float x, float z, float spacing)
    {
        float sq = spacing * spacing;
        foreach (var p in placed)
        {
            float dx = p.x - x, dz = p.z - z;
            if (dx * dx + dz * dz < sq) return true;
        }
        return false;
    }

    static float Lerp(float a, float b, double t) => a + (b - a) * (float)t;
}
