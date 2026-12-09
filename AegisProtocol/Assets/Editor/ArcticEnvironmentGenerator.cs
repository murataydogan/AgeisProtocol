using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Form = ArcticModelGenerator.Form;
using static ArcticModelGenerator;

public static class ArcticEnvironmentGenerator
{
    const string Folder = "Assets/Resources/Environment";
    const string Geometry = Folder + "/Geometry";
    static readonly Color Shadow = Pigment(0x0B192C);
    static readonly Color Ice = Pigment(0x1E3A5F);
    static readonly Color Steel = Pigment(0x476381);
    static readonly Color Snow = Pigment(0xE2E8F0);
    static readonly Color Frost = Pigment(0x8DAFC8);
    static readonly Color Violet = Pigment(0x9B4DFF, 0.85f);
    static readonly Color Plasma = Pigment(0xD8A5FF, 0.92f);
    static readonly Color Red = Pigment(0xE03A3A, 0.9f);
    static readonly Color Amber = Pigment(0xF59E0B, 0.8f);
    static Material surface;

    [MenuItem("Aegis Protocol/Generate Arctic Environment")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Resources", "Environment");
        if (!AssetDatabase.IsValidFolder(Geometry))
            AssetDatabase.CreateFolder(Folder, "Geometry");
        surface = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Models/ArcticSurface.mat");
        if (surface == null) throw new InvalidOperationException("ArcticSurface is missing.");
        SaveMaterial("SnowTiles", "AegisProtocol/Arctic Terrain");
        SaveMaterial("SnowAndEnergy", "AegisProtocol/Arctic Particles");
        SavePrefab("FrozenPerimeter", Perimeter);
        SavePrefab("PurplePortal", Portal);
        SavePrefab("RedGate", Gate);
        SavePrefab("TechScrap", Scrap);
        AssetDatabase.SaveAssets();
    }

    static void SaveMaterial(string key, string shaderName)
    {
        string path = Folder + "/" + key + ".mat";
        if (AssetDatabase.LoadMainAssetAtPath(path) != null) return;
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new InvalidOperationException("Missing shader " + shaderName);
        AssetDatabase.CreateAsset(new Material(shader) { name = key }, path);
    }

    static void SavePrefab(string key, Action<GameObject> shape)
    {
        string path = Folder + "/" + key + ".prefab";
        if (AssetDatabase.LoadMainAssetAtPath(path) != null) return;
        var root = new GameObject(key);
        try
        {
            shape(root);
            if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                throw new InvalidOperationException("Could not save " + path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static MeshRenderer MeshPart(GameObject node, string key, Form form)
    {
        string path = Geometry + "/" + key + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = form.ToMesh(key, false);
            AssetDatabase.CreateAsset(mesh, path);
        }
        node.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = node.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = surface;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    static GameObject Part(GameObject root, string name, string key, Form form, Vector3 offset)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = offset;
        MeshPart(child, key, form);
        return child;
    }

    static void Perimeter(GameObject root)
    {
        var form = new Form();
        form.Box(V(8, -.16f, 4.8f), V(38, .24f, 31), Pigment(0x2F4965));
        var sites = new[]
        {
            V(-1.55f, 0, -.25f), V(-2.25f, 0, 1.35f), V(-1.75f, 0, 4.5f),
            V(-2.1f, 0, 6.35f), V(-1.55f, 0, 10.45f), V(1.25f, 0, 10.9f),
            V(3.75f, 0, 11.35f), V(6.44f, 0, 10.9f), V(9.40f, 0, 10.95f),
            V(12.85f, 0, 11.3f), V(15.30f, 0, 10.9f), V(17.05f, 0, 9.6f),
            V(17.19f, 0, 7.0f), V(18.0f, 0, 3.5f), V(16.68f, 0, .8f),
            V(14.65f, 0, -.82f), V(11.75f, 0, -.83f), V(7.60f, 0, -.85f),
            V(3.65f, 0, -.9f), V(.55f, 0, -.82f)
        };
        for (int i = 0; i < sites.Length; i++)
        {
            Vector3 site = sites[i];
            float size = 0.74f + (i % 5) * 0.115f;
            form.Prism(site + Vector3.up * 0.02f, V(1.42f, .16f, .63f) * size, 8, .80f, Frost, Snow);
            if (i < 15)
            {
                form.Boulder(site, V(.86f, .51f + (i % 4) * .17f, .81f) * size, 21 + i * 29);
                form.Boulder(site + V(.31f, 0, .18f), V(.47f, .39f, .5f) * size, 49 + i * 17);
                if (i % 3 == 1)
                    form.Shard(site, site + V(-.34f, .89f, .13f) * size, .34f, Ice, Frost);
            }
        }
        for (int i = 0; i < 12; i++)
        {
            float x = i * 1.48f - .25f;
            float z = (i % 2 == 0) ? -.37f : 10.4f;
            form.Prism(V(x, -.01f, z), V(.68f, .06f, .22f), 6, .7f, Frost, Snow);
        }
        MeshPart(root, "FrozenPerimeter", form);
    }

    static void Portal(GameObject root)
    {
        var frame = new Form();
        Ring(frame, 0, .94f, .83f, .26f, 20, 20, Steel);
        Ring(frame, .15f, .93f, .89f, .038f, 20, 20, Shadow);
        for (int side = -1; side <= 1; side += 2)
        {
            float z = side * .70f;
            frame.Box(V(0, -.89f, z), V(.68f, .22f, .38f), Shadow);
            frame.Beam(V(-.05f, -.82f, z), V(0, -.42f, side * .77f), .22f, 4, Steel);
            frame.Box(V(.31f, -.85f, z), V(.10f, .06f, .22f), Violet);
        }
        MeshPart(root, "PortalFrame", frame);

        var outer = new Form();
        Ring(outer, .17f, .81f, .74f, .057f, 24, 24, Violet);
        Ring(outer, .207f, .816f, .775f, .029f, 24, 9, Plasma);
        var inner = new Form();
        Ring(inner, -.05f, .64f, .602f, .053f, 24, 24, Violet);
        Ring(inner, -.02f, .67f, .622f, .030f, 24, 13, Plasma);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * Mathf.PI * 2 / 3;
            Vector3 direction = V(0, Mathf.Cos(angle), Mathf.Sin(angle));
            inner.Beam(direction * .44f, direction * .62f, .039f, 4, Violet);
        }
        Transform outerTransform = Part(root, "Outer energy ring", "PortalOuter", outer, Vector3.zero).transform;
        Transform innerTransform = Part(root, "Inner energy ring", "PortalInner", inner, Vector3.zero).transform;
        root.AddComponent<ArcticPortal>().SetRings(outerTransform, innerTransform);
    }

    static void Gate(GameObject root)
    {
        var frame = new Form();
        frame.Box(V(0, .80f, 0), V(.51f, .28f, 2.11f), Shadow);
        frame.Box(V(.01f, .961f, 0), V(.48f, .09f, 2.04f), Frost);
        frame.Box(V(0, -.95f, 0), V(.71f, .10f, 1.96f), Steel);
        var lamps = new Form();
        for (int side = -1; side <= 1; side += 2)
        {
            float z = side * .83f;
            frame.Prism(V(0, -.01f, z), V(.61f, 1.65f, .38f), 4, .88f, Steel);
            frame.Box(V(.19f, -.12f, z), V(.30f, .60f, .26f), Ice);
            frame.Box(V(.29f, .49f, z), V(.11f, .22f, .21f), Shadow);
            lamps.Box(V(.35f, .49f, z), V(.036f, .14f, .145f), Red);
        }
        lamps.Box(V(.06f, 1.02f, 0), V(.11f, .035f, 1.18f), Red);
        MeshPart(root, "GateHousing", frame);
        var panel = new Form();
        panel.Box(V(0, -.10f, 0), V(.24f, 1.58f, .594f), Ice);
        panel.Box(V(.135f, -.10f, 0), V(.08f, 1.41f, .52f), Steel);
        panel.Box(V(.187f, .26f, 0), V(.036f, .13f, .48f), Pigment(0xA7363F));
        panel.Box(V(.187f, -.46f, 0), V(.036f, .075f, .40f), Red);
        Transform left = Part(root, "Left door", "GatePanel", panel, V(0, 0, -.301f)).transform;
        Transform right = Part(root, "Right door", "GatePanel", panel, V(0, 0, .301f)).transform;
        var warning = Part(root, "Warning lamps", "GateLamps", lamps, Vector3.zero).GetComponent<Renderer>();
        root.AddComponent<ArcticGate>().Configure(left, right, warning);
    }

    static void Scrap(GameObject root)
    {
        var form = new Form();
        form.Prism(Vector3.zero, V(.39f, .13f, .33f), 6, .8f, Shadow);
        form.Prism(V(0, .064f, 0), V(.33f, .065f, .27f), 6, .82f, Steel);
        form.Prism(V(0, .106f, 0), V(.17f, .038f, .168f), 6, .76f, Amber);
        for (int side = -1; side <= 1; side += 2)
        {
            form.Box(V(side * .145f, .05f, 0), V(.078f, .085f, .24f), Frost);
            form.Box(V(side * .145f, .102f, .07f), V(.043f, .022f, .077f), Amber);
        }
        MeshPart(root, "TechScrap", form);
    }

    static void Ring(Form form, float x, float outer, float inner, float depth,
        int segments, int visibleSegments, Color color)
    {
        for (int i = 0; i < visibleSegments; i++)
        {
            float angle = i * Mathf.PI * 2 / segments;
            float next = (i + 1) * Mathf.PI * 2 / segments;
            Vector3 a = RingPoint(x + depth / 2, outer, angle);
            Vector3 b = RingPoint(x + depth / 2, outer, next);
            Vector3 c = RingPoint(x + depth / 2, inner, next);
            Vector3 d = RingPoint(x + depth / 2, inner, angle);
            Vector3 depthOffset = Vector3.left * depth;
            Face(a, b, c, d);
            Face(d + depthOffset, c + depthOffset, b + depthOffset, a + depthOffset);
            Face(a, a + depthOffset, b + depthOffset, b);
            Face(c, c + depthOffset, d + depthOffset, d);
            if (visibleSegments == segments) continue;
            if (i == 0) Face(d, d + depthOffset, a + depthOffset, a);
            if (i == visibleSegments - 1) Face(b, b + depthOffset, c + depthOffset, c);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            form.Triangle(a, b, c, color);
            form.Triangle(a, c, d, color);
        }
    }

    static Vector3 RingPoint(float x, float radius, float angle) =>
        V(x, Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
}
