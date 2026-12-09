using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ArcticModelGenerator
{
    const string Folder = "Assets/Resources/Models";
    const string Geometry = Folder + "/Geometry";
    static readonly Color Shadow = Pigment(0x0B192C);
    static readonly Color RockIce = Pigment(0x1E3A5F);
    static readonly Color Steel = Pigment(0x45647B);
    static readonly Color Frost = Pigment(0x8FC4DB);
    static readonly Color Snow = Pigment(0xE2E8F0);
    static readonly Color Grid = Pigment(0x38BDF8, 0.72f);
    static readonly Color Cyan = Pigment(0x54F6EB, 0.9f);
    static readonly Color Orange = Pigment(0xF59E0B, 0.9f);
    static readonly Color Hot = Pigment(0xFFE9A3, 0.95f);
    static readonly Color Yellow = Pigment(0xF2C230);
    static readonly Color Violet = Pigment(0x9B98FF, 0.8f);

    [MenuItem("Aegis Protocol/Generate Arctic Models")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Resources", "Models");
        if (!AssetDatabase.IsValidFolder(Geometry))
            AssetDatabase.CreateFolder(Folder, "Geometry");

        const string materialPath = Folder + "/ArcticSurface.mat";
        Material surface = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (surface == null)
        {
            Shader shader = Shader.Find("AegisProtocol/Arctic Models");
            if (shader == null) throw new InvalidOperationException("Arctic model shader is unavailable.");
            surface = new Material(shader) { name = "Arctic Surface" };
            AssetDatabase.CreateAsset(surface, materialPath);
        }

        Save("turret_machinegun", MachineGun, surface);
        Save("turret_slow", Slow, surface);
        Save("turret_laser", Laser, surface);
        Save("enemy_swarmer", Swarmer, surface);
        Save("enemy_stalker", Stalker, surface);
        Save("enemy_brute", Brute, surface);
        Save("engineer", Engineer, surface);
        Save("core", Core, surface);
        Save("rock", IceRock, surface);
        AssetDatabase.SaveAssets();
    }

    static void Save(string key, Action<Form> sculpt, Material surface)
    {
        foreach (string file in Directory.EnumerateFiles(Folder))
        {
            if (Path.GetFileNameWithoutExtension(file).Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("Arctic models: kept existing asset " + file);
                return;
            }
        }

        var form = new Form();
        sculpt(form);
        string meshPath = Geometry + "/" + key + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = form.ToMesh(key);
            AssetDatabase.CreateAsset(mesh, meshPath);
        }

        var root = new GameObject(key);
        try
        {
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = surface;
            if (PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + key + ".prefab") == null)
                throw new InvalidOperationException("Could not save model: " + key);
            Debug.Log($"Arctic models: {key}, {mesh.GetIndexCount(0) / 3} triangles, {mesh.bounds.size}");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void TurretBase(Form f, Color indicator)
    {
        f.Prism(V(0, .08f, 0), V(.79f, .16f, .79f), 8, .86f, Shadow);
        f.Prism(V(0, .19f, 0), V(.68f, .12f, .68f), 8, .84f, Steel);
        f.Prism(V(0, .27f, 0), V(.48f, .07f, .48f), 8, 1, indicator);
        f.Prism(V(0, .34f, 0), V(.43f, .14f, .43f), 8, 1, RockIce);
    }

    static void MachineGun(Form f)
    {
        TurretBase(f, Orange);
        f.Prism(V(0, .56f, -.08f), V(.57f, .34f, .49f), 4, .87f, Steel);
        f.Box(V(0, .77f, -.12f), V(.35f, .08f, .33f), Snow);
        f.Box(V(0, .82f, -.12f), V(.10f, .025f, .23f), Orange);
        for (int i = -1; i <= 1; i += 2)
        {
            float x = i * .14f;
            f.Beam(V(x, .59f, .12f), V(x, .59f, .50f), .10f, 6, Shadow);
            f.Beam(V(x, .59f, .38f), V(x, .59f, .50f), .14f, 6, Steel);
            f.Beam(V(x, .59f, .50f), V(x, .59f, .513f), .077f, 6, Orange);
            f.Box(V(i * .25f, .56f, -.17f), V(.10f, .24f, .30f), RockIce);
        }
    }

    static void Slow(Form f)
    {
        TurretBase(f, Cyan);
        f.Prism(V(0, .42f, 0), V(.54f, .12f, .54f), 6, .88f, Snow);
        f.Shard(V(0, .41f, 0), V(.04f, 1.00f, 0), .37f, IceTint(Frost), Cyan);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * Mathf.PI * 2 / 3;
            Vector3 direction = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            f.Shard(Vector3.up * .40f + direction * .15f,
                Vector3.up * (.68f + i * .045f) + direction * .34f, .23f, Grid, Snow);
            f.Box(Vector3.up * .32f + direction * .28f, V(.105f, .08f, .105f), Cyan);
        }
    }

    static void Laser(Form f)
    {
        TurretBase(f, Violet);
        f.Prism(V(0, .53f, -.12f), V(.38f, .36f, .42f), 4, .66f, RockIce);
        f.Beam(V(0, .72f, -.30f), V(0, .72f, .40f), .24f, 8, Shadow);
        f.Beam(V(0, .72f, .20f), V(0, .72f, .42f), .31f, 8, Steel);
        f.Beam(V(0, .72f, .423f), V(0, .72f, .45f), .21f, 8, Violet);
        f.Beam(V(0, .72f, .45f), V(0, .72f, .465f), .10f, 8, Cyan);
        f.Box(V(0, .87f, -.04f), V(.10f, .07f, .48f), Violet);
        for (int i = -1; i <= 1; i += 2)
        {
            f.Box(V(i * .23f, .68f, .01f), V(.12f, .16f, .60f), Snow);
            f.Box(V(i * .23f, .77f, .01f), V(.051f, .025f, .42f), Violet);
        }
    }

    static void Swarmer(Form f)
    {
        f.Prism(V(0, .23f, -.09f), V(.52f, .30f, .63f), 6, .75f, Frost, Snow);
        f.Prism(V(0, .20f, .30f), V(.35f, .21f, .30f), 6, .78f, RockIce);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = .17f - i * .20f;
                f.Limb(V(side * .15f, .18f, z), V(side * .32f, .17f, z - .04f),
                    V(side * .39f, .036f, z + .04f), .07f, RockIce);
            }
            f.Box(V(side * .090f, .26f, .42f), V(.07f, .055f, .055f), Cyan);
            f.Shard(V(side * .10f, .32f, -.17f), V(side * .21f, .50f, -.31f), .13f, Grid, Snow);
        }
    }

    static void Stalker(Form f)
    {
        f.Prism(V(0, .40f, -.04f), V(.30f, .28f, .72f), 6, .72f, RockIce, Frost);
        f.Prism(V(0, .39f, .36f), V(.24f, .17f, .30f), 4, .82f, Steel);
        f.Shard(V(0, .45f, -.04f), V(0, .70f, -.27f), .24f, Frost, Grid);
        f.Shard(V(0, .40f, -.34f), V(0, .22f, -.63f), .16f, RockIce, Frost);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Limb(V(side * .10f, .42f, -.22f), V(side * .25f, .32f, -.36f),
                V(side * .19f, .04f, -.22f), .09f, Steel);
            f.Limb(V(side * .10f, .40f, .17f), V(side * .28f, .25f, .25f),
                V(side * .25f, .04f, .50f), .075f, RockIce);
            f.Shard(V(side * .07f, .35f, .42f), V(side * .13f, .29f, .63f), .10f, Frost, Snow);
            f.Box(V(side * .073f, .44f, .45f), V(.055f, .045f, .05f), Violet);
        }
    }

    static void Brute(Form f)
    {
        f.Prism(V(0, .54f, -.04f), V(.78f, .65f, .83f), 6, .73f, RockIce, Steel);
        f.Prism(V(0, .60f, .40f), V(.46f, .35f, .39f), 4, .77f, Shadow);
        f.Shard(V(0, .78f, -.08f), V(0, 1.11f, -.23f), .36f, Frost, Snow);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Prism(V(side * .37f, .72f, -.03f), V(.42f, .37f, .67f), 6, .8f, Steel, Frost);
            f.Shard(V(side * .28f, .79f, -.23f), V(side * .43f, 1.01f, -.37f), .26f, RockIce, Grid);
            f.Limb(V(side * .37f, .60f, .11f), V(side * .49f, .36f, .28f),
                V(side * .49f, .14f, .44f), .30f, RockIce);
            f.Box(V(side * .48f, .115f, .40f), V(.27f, .23f, .36f), Steel);
            f.Box(V(side * .25f, .115f, -.34f), V(.28f, .23f, .35f), Shadow);
            f.Box(V(side * .13f, .67f, .56f), V(.09f, .075f, .046f), Grid);
        }
    }

    static void Engineer(Form f)
    {
        f.Prism(V(0, .51f, 0), V(.38f, .38f, .26f), 6, .90f, Yellow);
        f.Prism(V(0, .80f, .026f), V(.30f, .27f, .28f), 8, .80f, Yellow, Snow);
        f.Box(V(0, .80f, .151f), V(.20f, .105f, .04f), Shadow);
        f.Box(V(0, .815f, .178f), V(.15f, .022f, .018f), Grid);
        f.Box(V(0, .57f, -.19f), V(.31f, .32f, .16f), RockIce);
        f.Box(V(0, .70f, -.19f), V(.32f, .065f, .17f), Yellow);
        f.Box(V(0, .57f, -.278f), V(.06f, .15f, .025f), Cyan);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Limb(V(side * .20f, .63f, 0), V(side * .25f, .47f, .015f),
                V(side * .25f, .37f, .057f), .125f, Yellow);
            f.Box(V(side * .25f, .35f, .067f), V(.099f, .09f, .10f), Shadow);
            f.Box(V(side * .09f, .22f, .005f), V(.133f, .33f, .15f), Steel);
            f.Box(V(side * .09f, .065f, .052f), V(.14f, .13f, .24f), Shadow);
        }
    }

    static void Core(Form f)
    {
        f.Prism(V(0, .12f, 0), V(1.48f, .24f, 1.48f), 8, .88f, Shadow);
        f.Prism(V(0, .25f, 0), V(1.34f, .08f, 1.34f), 8, 1, Orange);
        f.Prism(V(0, .36f, 0), V(1.27f, .17f, 1.27f), 8, .86f, Steel);
        f.Prism(V(0, .66f, 0), V(.57f, .48f, .57f), 8, .86f, RockIce);
        f.Shard(V(0, .62f, 0), V(0, 1.99f, 0), .75f, Orange, Hot);
        f.Prism(V(0, 1.26f, 0), V(.78f, .085f, .78f), 8, 1, Hot);
        for (int i = 0; i < 4; i++)
        {
            float angle = (i + .5f) * Mathf.PI / 2;
            Vector3 axis = V(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 foot = axis * .62f + Vector3.up * .33f;
            Vector3 shoulder = axis * .67f + Vector3.up * 1.24f;
            Vector3 tip = axis * .42f + Vector3.up * 1.68f;
            f.Limb(foot, shoulder, tip, .21f, Steel);
            f.Beam(shoulder, tip, .11f, 4, Snow);
            f.Box(axis * .69f + Vector3.up * .56f, V(.115f, .24f, .115f), Orange);
        }
    }

    static void IceRock(Form f)
    {
        f.Boulder(V(-.13f, 0, -.06f), V(.61f, .62f, .63f), 19);
        f.Boulder(V(.20f, 0, .10f), V(.43f, .39f, .45f), 47);
        f.Shard(V(.02f, .11f, -.20f), V(.24f, .49f, -.26f), .17f, Grid, Frost);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    internal static Color Pigment(int hex, float emission = 0)
    {
        Color color = (Color)new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
        color.a = emission;
        return color;
    }

    static Color IceTint(Color color) => Color.Lerp(color, RockIce, .22f);

    internal sealed class Form
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        public void Box(Vector3 center, Vector3 size, Color color)
        {
            Prism(center, size, 4, 1, color);
        }

        public void Prism(Vector3 center, Vector3 size, int sides, float taper, Color color, Color? top = null)
        {
            Tapered(center, Quaternion.identity, size, sides, taper, color, top ?? color);
        }

        public void Beam(Vector3 from, Vector3 to, float width, int sides, Color color)
        {
            Vector3 axis = to - from;
            Tapered((from + to) / 2, Quaternion.FromToRotation(Vector3.up, axis),
                V(width, axis.magnitude, width), sides, 1, color, color);
        }

        public void Limb(Vector3 start, Vector3 joint, Vector3 end, float width, Color color)
        {
            Beam(start, joint, width, 4, color);
            Beam(joint, end, width * .81f, 4, color);
        }

        public void Shard(Vector3 from, Vector3 to, float width, Color lower, Color upper)
        {
            Vector3 axis = to - from;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, axis);
            const int sides = 5;
            Vector3 size = V(width, 0, width);
            var bottom = Ring(from, rotation, size * .56f, sides);
            var waist = Ring(Vector3.Lerp(from, to, .40f), rotation, size, sides);
            Band(bottom, waist, lower);
            Cap(bottom, from, lower, false);
            for (int i = 0; i < sides; i++)
                Triangle(waist[i], to, waist[(i + 1) % sides], i % 2 == 0 ? upper : lower);
        }

        public void Boulder(Vector3 origin, Vector3 size, int seed)
        {
            var random = new System.Random(seed);
            const int sides = 7;
            var ground = Ring(origin, Quaternion.identity, size * .69f, sides);
            var shoulder = Ring(origin + Vector3.up * size.y * .55f, Quaternion.identity, size, sides);
            Vector3 summit = origin + V(size.x * .11f, size.y, -size.z * .09f);
            var rim = Ring(origin + Vector3.up * size.y * .82f, Quaternion.identity, size * .68f, sides);
            for (int i = 0; i < sides; i++)
            {
                shoulder[i] += V((float)(random.NextDouble() - .5) * size.x * .21f,
                    (float)(random.NextDouble() - .5) * size.y * .30f,
                    (float)(random.NextDouble() - .5) * size.z * .21f);
                rim[i] += V(0, (float)(random.NextDouble() - .5) * size.y * .23f, 0);
            }
            Cap(ground, origin, RockIce, false);
            Band(ground, shoulder, RockIce);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Triangle(shoulder[i], rim[i], rim[next], i % 3 == 0 ? Snow : Steel);
                Triangle(shoulder[i], rim[next], shoulder[next], RockIce);
                Triangle(rim[i], summit, rim[next], i % 3 == 0 ? Frost : Snow);
            }
        }

        void Tapered(Vector3 center, Quaternion rotation, Vector3 size, int sides, float taper, Color color, Color top)
        {
            Vector3 rise = rotation * (Vector3.up * size.y / 2);
            var bottom = Ring(center - rise, rotation, size, sides);
            var upper = Ring(center + rise, rotation, size * taper, sides);
            Band(bottom, upper, color);
            Cap(bottom, center - rise, color, false);
            Cap(upper, center + rise, top, true);
        }

        static Vector3[] Ring(Vector3 center, Quaternion rotation, Vector3 size, int sides)
        {
            var points = new Vector3[sides];
            // Square sections use their full requested width and depth.
            float radius = sides == 4 ? Mathf.Sqrt(.5f) : .5f;
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + .5f) * 2 * Mathf.PI / sides;
                points[i] = center + rotation * V(Mathf.Cos(angle) * size.x * radius,
                    0, Mathf.Sin(angle) * size.z * radius);
            }
            return points;
        }

        void Band(Vector3[] bottom, Vector3[] upper, Color color)
        {
            for (int i = 0; i < bottom.Length; i++)
            {
                int next = (i + 1) % bottom.Length;
                Triangle(bottom[i], upper[i], upper[next], color);
                Triangle(bottom[i], upper[next], bottom[next], color);
            }
        }

        void Cap(Vector3[] rim, Vector3 center, Color color, bool upper)
        {
            for (int i = 0; i < rim.Length; i++)
            {
                int next = (i + 1) % rim.Length;
                if (upper) Triangle(center, rim[next], rim[i], color);
                else Triangle(center, rim[i], rim[next], color);
            }
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            triangles.Add(vertices.Count);
            triangles.Add(vertices.Count + 1);
            triangles.Add(vertices.Count + 2);
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            for (int i = 0; i < 3; i++)
            {
                normals.Add(normal);
                colors.Add(color);
            }
        }

        public Mesh ToMesh(string name, bool groundPivot = true)
        {
            if (groundPivot)
            {
                float bottom = vertices[0].y;
                foreach (Vector3 vertex in vertices)
                    bottom = Mathf.Min(bottom, vertex.y);
                for (int i = 0; i < vertices.Count; i++)
                    vertices[i] -= Vector3.up * bottom;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
