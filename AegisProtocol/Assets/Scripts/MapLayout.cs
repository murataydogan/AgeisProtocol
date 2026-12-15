using UnityEngine;

using System;
using System.Collections.Generic;

[Serializable]
public class Vector2IntData
{
    public int x;
    public int y;

    public Vector2Int ToVector2Int() => new Vector2Int(x, y);
}

[Serializable]
public class HotspotData
{
    public List<Vector2IntData> H1_U_ici;
    public List<Vector2IntData> H2_Kivrim;
    public List<Vector2IntData> H3_Merkez;
    public List<Vector2IntData> H4_Cekirdek_Onu;
}

[Serializable]
public class MapLayout
{
    [Serializable] public class Size { public int width, height; }
    public Size gridSize;
    public static MapLayout Load() => JsonUtility.FromJson<MapLayout>(Resources.Load<TextAsset>("map_layout").text);
    public Vector3 World(Vector2IntData point, float height = 0.2f) =>
        new Vector3(point.x + 0.5f, height, gridSize.height - point.y - 0.5f);

    public List<Vector2Int> Cells(List<Vector2IntData> points)
    {
        var result = new List<Vector2Int>();
        for (int i = 1; i < points.Count; i++)
        {
            var a = points[i-1].ToVector2Int();
            var b = points[i].ToVector2Int();
            if (a.x != b.x && a.y != b.y) throw new InvalidOperationException("Diagonal map segment");
            var step = new Vector2Int(Math.Sign(b.x-a.x), Math.Sign(b.y-a.y));
            for (; a != b; a += step) result.Add(a);
        }
        return result;
    }

    public List<Vector3> Route(Vector2IntData start, List<Vector2IntData> points)
    {
        var path = new List<Vector3> { World(start) };
        foreach (var point in points) path.Add(World(point));
        for (int i = 1; i < commonPath_Waypoints.Count; i++) path.Add(World(commonPath_Waypoints[i]));
        return path;
    }
    public Vector2IntData engineerStart;
    public Vector2IntData corePosition;
    public Vector2IntData portalPosition;
    public Vector2IntData redGatePosition;
    public Vector2IntData mergePoint;

    public List<Vector2IntData> iceRocks;
    public HotspotData hotspots;

    public List<Vector2IntData> pathA_Waypoints;
    public List<Vector2IntData> pathB_Waypoints;
    public List<Vector2IntData> commonPath_Waypoints;
}