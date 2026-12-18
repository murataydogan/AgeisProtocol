using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Grid Size")]
    public int width = 16;
    public int height = 10;
    public float cellSize = 1.0f;

    [Header("Spawn Protection")]
    public float spawnNoBuildRadius = 2.0f; // Portal ve Kirmizi Kapi etrafinda kule dikilemez (spawn camp engeli)

    [Header("Special Objects")]
    public Transform portalTransform;
    public Transform redGateTransform;
    public Transform coreTransform;

    [Header("Waypoints")]
    public List<Vector3> waypointsPathA = new List<Vector3>();
    public List<Vector3> waypointsPathB = new List<Vector3>();

    private GridCell[,] gridMatrix;

    // Kirmizi Kapi: 5. dalgaya kadar sonuk, 4. dalga bitince yanip soner, sonra tam parlak
    private Renderer redGateRenderer;
    private ArcticGate redGateVisual;
    private Light redGateLight;
    private bool redGateActive = false;

    // GDD Color Palette
    private readonly Color colorBuildable = new Color(0.22f, 0.74f, 0.97f); // Grid Cyan #38BDF8
    private readonly Color colorPath = new Color(0.043f, 0.098f, 0.173f);  // Deep Shadow / Dark Road #0B192C
    private readonly Color colorIceRock = new Color(0.118f, 0.227f, 0.373f); // Ice Rock #1E3A5F
    private readonly Color colorCore = new Color(0.96f, 0.62f, 0.043f);     // Plasma Core #F59E0B
    private readonly Color colorPortal = new Color(0.608f, 0.302f, 1f);     // Purple Portal #9B4DFF
    private readonly Color colorRedGate = new Color(0.878f, 0.227f, 0.227f); // Red Gate #E03A3A

    public MapLayout Layout { get; private set; }
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Layout = MapLayout.Load();
            width = Layout.gridSize.width;
            height = Layout.gridSize.height;
        }
        else Destroy(gameObject);
    }

    void Start()
    {
        BuildGridFromLayout();
    }

    public void BuildGridFromLayout()
    {
        while (transform.childCount > 0)
        {
            DestroyImmediate(transform.GetChild(0).gameObject);
        }

        gridMatrix = new GridCell[width, height];

        List<Vector2Int> pathACells = Layout.Cells(Layout.pathA_Waypoints);
        List<Vector2Int> pathBCells = Layout.Cells(Layout.pathB_Waypoints);
        List<Vector2Int> commonCells = Layout.Cells(Layout.commonPath_Waypoints);
        List<Vector2Int> rockCells = Layout.iceRocks.ConvertAll(r => r.ToVector2Int());

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                CellType type = CellType.Buildable;
                Color cellColor = colorBuildable;
                float heightOffset = 0.2f;

                if (rockCells.Contains(pos))
                {
                    type = CellType.IceRock;
                    cellColor = colorIceRock;
                    heightOffset = 0.7f;
                }
                else if (pathACells.Contains(pos))
                {
                    type = CellType.PathA;
                    cellColor = colorPath;
                    heightOffset = 0.1f;
                }
                else if (pathBCells.Contains(pos))
                {
                    type = CellType.PathB;
                    cellColor = colorPath;
                    heightOffset = 0.1f;
                }
                else if (commonCells.Contains(pos))
                {
                    type = CellType.CommonPath;
                    cellColor = colorPath;
                    heightOffset = 0.1f;
                }

                GameObject cellObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cellObj.name = $"Cell_{x}_{y}";
                cellObj.transform.parent = this.transform;
                cellObj.transform.position = new Vector3(x + 0.5f, heightOffset * 0.5f, height - y - 0.5f);
                cellObj.transform.localScale = new Vector3(0.95f, heightOffset, 0.95f);

                GridCell gridCell = cellObj.AddComponent<GridCell>();
                gridCell.Initialize(x, y, type, cellColor);

                if (type == CellType.IceRock)
                {
                    AddIceRockDetail(cellObj);
                }

                gridMatrix[x, y] = gridCell;
            }
        }

        if (ArcticTerrain.Create(transform, gridMatrix) == null)
        {
            foreach (GridCell cell in gridMatrix) cell.UseFallbackSurface();
        }

        SpawnSpecialLandmarks();
        ArcticEnvironment.Create(transform, width, height, portalTransform, redGateTransform, coreTransform);
        ArcticSurroundings.Create(transform, width, height, portalTransform.position, redGateTransform.position, coreTransform.position);
        BuildWaypoints();
        ApplySpawnProtection();

        Debug.Log("Aegis Protocol Map initialized successfully according to GDD!");
    }

    void ApplySpawnProtection()
    {
        Vector2[] spawns = { Layout.pathA_Waypoints[0].ToVector2Int() + Vector2.one * 0.5f, Layout.pathB_Waypoints[0].ToVector2Int() + Vector2.one * 0.5f };
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GridCell c = gridMatrix[x, y];
                if (c == null || c.cellType != CellType.Buildable) continue;
                Vector2 center = new Vector2(x + 0.5f, y + 0.5f);
                foreach (Vector2 s in spawns)
                {
                    if (Vector2.Distance(center, s) <= spawnNoBuildRadius) { c.blockedBySpawn = true; break; }
                }
            }
        }
    }

    void AddIceRockDetail(GameObject parentCell)
    {
        GameObject rockTop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rockTop.name = "RockCrystal";
        rockTop.transform.parent = parentCell.transform;
        rockTop.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        rockTop.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f);
        rockTop.transform.localRotation = Quaternion.Euler(15f, 25f, 10f);

        Renderer r = rockTop.GetComponent<Renderer>();
        if (ModelLibrary.Attach(parentCell, "rock") != null)
            r.enabled = false;
        else
            TintPlaceholder(r, colorIceRock);
    }

    void SpawnSpecialLandmarks()
    {
        // 1. Purple Portal (-1, 2)
        GameObject portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        portal.name = "PurplePortal_GateA";
        portal.transform.parent = this.transform;
        portal.transform.position = Layout.World(Layout.portalPosition, 1f);
        portal.transform.localScale = new Vector3(1.2f, 0.3f, 1.2f);
        portal.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        GameObject portalArt = ArcticEnvironment.Spawn("PurplePortal", portal.transform, portal.transform.position);
        SetLandmarkRenderer(portal, portalArt, colorPortal);
        AddLight(portal, colorPortal, 3.0f, 1.15f);
        portalTransform = portal.transform;

        // 2. Red Gate (-1, 8)
        GameObject redGate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        redGate.name = "RedGate_GateB";
        redGate.transform.parent = this.transform;
        redGate.transform.position = Layout.World(Layout.redGatePosition, 1f);
        redGate.transform.localScale = new Vector3(0.5f, 2f, 1.4f);
        GameObject gateArt = ArcticEnvironment.Spawn("RedGate", redGate.transform, redGate.transform.position);
        redGateVisual = gateArt != null ? gateArt.GetComponent<ArcticGate>() : null;
        SetLandmarkRenderer(redGate, gateArt, colorRedGate);
        redGateTransform = redGate.transform;
        redGateRenderer = gateArt == null ? redGate.GetComponent<Renderer>() : null;
        redGateLight = AddLight(redGate, colorRedGate, 2.8f, 0.25f);
        SetRedGateGlow(redGateActive ? 1f : 0.25f);
        if (redGateActive && redGateVisual != null) redGateVisual.SetProgress(1f);

        // 3. Energy Core (16, 4) - 100 HP Target
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "EnergyCore_Target";
        core.transform.parent = this.transform;
        core.transform.position = Layout.World(Layout.corePosition, 1.2f);
        core.transform.localScale = new Vector3(1.6f, 1.5f, 1.6f);
        coreTransform = core.transform;
        if (ModelLibrary.Attach(core, "core") == null)
            TintPlaceholder(core.GetComponent<Renderer>(), colorCore);
        AddLight(core, colorCore, 4.25f, 2.4f);
    }

    void SetRedGateGlow(float k)
    {
        if (redGateRenderer != null)
            TintPlaceholder(redGateRenderer, colorRedGate * k);
        if (redGateVisual != null) redGateVisual.SetWarning(k >= 1f);
        if (redGateLight != null)
            redGateLight.intensity = k;
    }

    public void ActivateRedGate()
    {
        if (redGateActive) return;
        redGateActive = true;
        SetRedGateGlow(1.6f);
    }

    public void WarnGate(float remaining)
    {
        SetRedGateGlow(Mathf.Repeat(remaining, 0.6f) < 0.3f ? 1.6f : 0.25f);
        if (remaining <= ArcticGate.Duration && redGateVisual != null)
            redGateVisual.SetProgress(1f - remaining / ArcticGate.Duration);
    }

    public void FinishGate()
    {
        AegisAudio.Play("gate_open", 1f, false);
        SetRedGateGlow(1f);
        if (redGateVisual != null) redGateVisual.SetProgress(1f);
    }

    static void SetLandmarkRenderer(GameObject host, GameObject visual, Color fallback)
    {
        Renderer renderer = host.GetComponent<Renderer>();
        if (visual != null) renderer.enabled = false;
        else TintPlaceholder(renderer, fallback);
    }

    static void TintPlaceholder(Renderer renderer, Color color)
    {
        var properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        color.a = 1f;
        properties.SetColor("_Color", color);
        properties.SetColor("_BaseColor", color);
        renderer.SetPropertyBlock(properties);
    }

    static Light AddLight(GameObject parent, Color lightColor, float range, float intensity)
    {
        GameObject lightObj = new GameObject("GlowLight");
        lightObj.transform.parent = parent.transform;
        lightObj.transform.position = parent.transform.position + Vector3.up * 0.17f;

        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = lightColor;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        return l;
    }

    void BuildWaypoints()
    {
        waypointsPathA = Layout.Route(Layout.portalPosition, Layout.pathA_Waypoints);
        waypointsPathB = Layout.Route(Layout.redGatePosition, Layout.pathB_Waypoints);
    }

    public GridCell GetCell(int x, int y)
    {
        if (x >= 0 && x < width && y >= 0 && y < height && gridMatrix != null)
        {
            return gridMatrix[x, y];
        }
        return null;
    }

    public GridCell GetCellFromWorldPos(Vector3 worldPos)
    {
        int x = Mathf.FloorToInt(worldPos.x);
        int y = height - 1 - Mathf.FloorToInt(worldPos.z);
        return GetCell(x, y);
    }

}
