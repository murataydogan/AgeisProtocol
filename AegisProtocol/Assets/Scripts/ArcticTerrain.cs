using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class ArcticTerrain : MonoBehaviour
{
    static readonly int Hover = Shader.PropertyToID("_Hover");
    static readonly int HoverTint = Shader.PropertyToID("_HoverTint");
    Mesh mesh;
    MeshRenderer surface;
    MaterialPropertyBlock properties;
    GridCell hovered;
    Color hoverColor;

    public static ArcticTerrain Create(Transform parent, GridCell[,] cells)
    {
        Material material = Resources.Load<Material>("Environment/SnowTiles");
        if (material == null) return null;
        var visual = new GameObject("Snow tiles");
        visual.transform.SetParent(parent, false);
        var terrain = visual.AddComponent<ArcticTerrain>();
        terrain.Build(cells, material);
        return terrain;
    }

    void Build(GridCell[,] cells, Material material)
    {
        var vertices = new List<Vector3>(cells.Length * 20);
        var colors = new List<Color>(vertices.Capacity);
        var uv = new List<Vector2>(vertices.Capacity);
        var styles = new List<Vector2>(vertices.Capacity);
        var triangles = new List<int>(cells.Length * 30);
        foreach (GridCell cell in cells)
        {
            Bounds bounds = cell.GetComponent<Renderer>().bounds;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3 a = new Vector3(min.x, max.y, min.z);
            Vector3 b = new Vector3(min.x, max.y, max.z);
            Vector3 c = new Vector3(max.x, max.y, max.z);
            Vector3 d = new Vector3(max.x, max.y, min.z);
            Vector3 down = Vector3.down * bounds.size.y;
            Color top = TileColor(cell);
            Color side = Color.Lerp(top, Pigment(0x0B192C), 0.49f);
            AddFace(a, b, c, d, top, cell.cellType, true);
            AddFace(a, d, d + down, a + down, side, cell.cellType, false);
            AddFace(d, c, c + down, d + down, side, cell.cellType, false);
            AddFace(c, b, b + down, c + down, side, cell.cellType, false);
            AddFace(b, a, a + down, b + down, side, cell.cellType, false);
            cell.UseTerrain(this);
        }
        mesh = new Mesh { name = "Snow tile surface" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, styles);
        mesh.SetTriangles(triangles, 0);
        mesh.UploadMeshData(true);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        surface = gameObject.AddComponent<MeshRenderer>();
        surface.sharedMaterial = material;
        surface.shadowCastingMode = ShadowCastingMode.Off;
        surface.receiveShadows = false;
        properties = new MaterialPropertyBlock();

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, CellType type, bool top)
        {
            int index = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(a));
            vertices.Add(transform.InverseTransformPoint(b));
            vertices.Add(transform.InverseTransformPoint(c));
            vertices.Add(transform.InverseTransformPoint(d));
            uv.Add(Vector2.zero);
            uv.Add(Vector2.up);
            uv.Add(Vector2.one);
            uv.Add(Vector2.right);
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                styles.Add(new Vector2((int)type, top ? 1f : 0f));
            }
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
            triangles.Add(index);
            triangles.Add(index + 2);
            triangles.Add(index + 3);
        }
    }

    static Color TileColor(GridCell cell)
    {
        if (cell.cellType == CellType.IceRock) return Pigment(0x1E3A5F);
        if (cell.cellType != CellType.Buildable)
            return Color.Lerp(Pigment(0x0B192C), Pigment(0x1E3A5F), 0.38f);
        float snow = ((cell.gridX * 13 + cell.gridY * 7) % 9) / 8f;
        return Color.Lerp(Pigment(0xA3BCD2), Pigment(0xE2E8F0), snow * 0.42f + 0.21f);
    }

    internal static Color Pigment(int rgb)
    {
        Color color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
    }

    public void SetHover(GridCell cell, bool show, Color color)
    {
        if (show)
        {
            if (hovered == cell && color == hoverColor) return;
            hovered = cell;
            hoverColor = color;
            properties.SetVector(Hover, new Vector4(cell.gridX, Mathf.Floor(cell.transform.position.z), 1f, 0f));
            properties.SetColor(HoverTint, color);
        }
        else
        {
            if (hovered != cell) return;
            hovered = null;
            properties.SetVector(Hover, Vector4.zero);
        }
        surface.SetPropertyBlock(properties);
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
