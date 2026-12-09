using UnityEngine;

public enum CellType
{
    Buildable,
    PathA,
    PathB,
    CommonPath,
    IceRock
}

public class GridCell : MonoBehaviour
{
    public int gridX;
    public int gridY;
    public CellType cellType;
    public GameObject placedTurret;
    public bool blockedBySpawn = false; // Portal/Kirmizi Kapi etrafinda insa yasagi

    private Renderer cellRenderer;
    private Color defaultColor;
    private ArcticTerrain terrain;
    private Material fallbackMaterial;

    public bool IsBuildable => cellType == CellType.Buildable && placedTurret == null && !blockedBySpawn;

    public void Initialize(int x, int y, CellType type, Color color)
    {
        gridX = x;
        gridY = y;
        cellType = type;
        defaultColor = color;

        cellRenderer = GetComponent<Renderer>();
    }

    public void UseTerrain(ArcticTerrain surface)
    {
        terrain = surface;
        if (cellRenderer != null) cellRenderer.enabled = false;
    }

    public void UseFallbackSurface()
    {
        if (cellRenderer == null || fallbackMaterial != null) return;
        fallbackMaterial = new Material(cellRenderer.sharedMaterial) { color = defaultColor };
        cellRenderer.sharedMaterial = fallbackMaterial;
    }

    public void SetHover(bool isHovered, bool isValidRange = true)
    {
        Color color = IsBuildable ? (isValidRange ? Color.green : Color.yellow) : Color.red;
        if (terrain != null)
        {
            terrain.SetHover(this, isHovered, color);
            return;
        }
        UseFallbackSurface();
        if (fallbackMaterial != null) fallbackMaterial.color = isHovered ? color : defaultColor;
    }

    void OnDestroy()
    {
        if (fallbackMaterial != null) Destroy(fallbackMaterial);
    }

    public Vector3 GetWorldCenter()
    {
        return transform.position + Vector3.up * 0.1f;
    }
}