using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// 로비 맵 생성기.
// 1) Tools/Lobby/47칸 외곽선 RuleTile 만들기 — Project 창에서 고른 wall_band_47_{테마}_v01.png(32px 8×6칸)를 48칸으로 자르고,
//    같은 폴더의 Tiles/WallOutline/에 rt_wall_band_{테마}(RuleTile)를 만든다.
// 2) Tools/Lobby/로비 맵 생성 — 프로젝트의 LobbyMapLayoutData로 World_* 프리팹 타일맵을 다시 칠한다.
//    바닥(FloorTilemap) = 방 칸, 뒤쪽 벽 3줄(WallTilemap) = 위가 빈 바닥 칸 위, 외곽선(OutlineTilemap) = 바닥·벽 바깥 1칸 고리 + 칸막이 칸,
//    BG_Tilemap은 비운다(배경은 카메라 배경색), 배치 칸(PlacementTilemap) = 바닥·벽 칸, 벽 배치 칸(PlacementWallTilemap) = 벽 칸.
public static class LobbyMapBuilder
{
    // 47칸 시트의 칸 순서 = 이웃 마스크(이웃 칸이 같은 외곽선이면 표시). N E S W = 상하좌우, ne se sw nw = 대각선(양옆 둘 다 있을 때만 의미).
    // 시트 픽셀을 분석해 정했다(테마 10종 모두 같은 배치). 46·47번 = 사방이 다 이어진 빈칸.
    private static readonly string[] BAND_MASKS =
    {
        "", "N", "E", "NE", "NE ne", "S", "NS", "ES", "NES", "NES ne", "ES se", "NES se", "NES ne se", "W", "NW", "EW",
        "NEW", "NEW ne", "SW", "NSW", "ESW", "NESW", "NESW ne", "ESW se", "NESW se", "NESW ne se", "SW sw", "NSW sw", "ESW sw", "NESW sw", "NESW ne sw", "ESW se sw",
        "NESW se sw", "NESW ne se sw", "NW nw", "NEW nw", "NEW ne nw", "NSW nw", "NESW nw", "NESW ne nw", "NESW se nw", "NESW ne se nw", "NSW sw nw", "NESW sw nw", "NESW ne sw nw", "NESW se sw nw",
        "NESW ne se sw nw",
    };

    private const int BAND_CELL = 32;
    private const int WALL_ROWS = 3;

    [MenuItem("Tools/Lobby/47칸 외곽선 RuleTile 만들기 (선택한 그림)")]
    private static void BuildSelectedBandTiles()
    {
        var textures = Selection.objects.OfType<Texture2D>().ToList();
        if (textures.Count == 0)
        {
            EditorUtility.DisplayDialog("47칸 외곽선", "Project 창에서 wall_band_47_*.png를 골라 주세요.", "확인");
            return;
        }

        foreach (var texture in textures)
            BuildBandTile(AssetDatabase.GetAssetPath(texture));
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lobby/로비 맵 생성")]
    private static void BuildMapMenu()
    {
        var data = FindLayoutData();
        if (data == null)
        {
            EditorUtility.DisplayDialog("로비 맵 생성", "LobbyMapLayoutData 에셋이 없습니다(Create > Lobby > Map Layout Data).", "확인");
            return;
        }
        Debug.Log(BuildAll(data));
    }

    public static LobbyMapLayoutData FindLayoutData()
    {
        var guid = AssetDatabase.FindAssets("t:LobbyMapLayoutData").FirstOrDefault();
        return guid != null ? AssetDatabase.LoadAssetAtPath<LobbyMapLayoutData>(AssetDatabase.GUIDToAssetPath(guid)) : null;
    }

    // 시트를 자르고 RuleTile을 만든다. 반환 = RuleTile 경로.
    public static string BuildBandTile(string sheetPath)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
        string sheetName = Path.GetFileNameWithoutExtension(sheetPath);
        string theme = sheetName.Replace("wall_band_47_", "").Replace("_v01", "");

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
        int columns = texture.width / BAND_CELL, rows = texture.height / BAND_CELL;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = BAND_CELL;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        var sheet = new List<SpriteMetaData>();
        for (int i = 0; i < columns * rows; i++)
        {
            int col = i % columns, row = i / columns;
            sheet.Add(new SpriteMetaData
            {
                name = $"{sheetName}_{i}",
                rect = new Rect(col * BAND_CELL, texture.height - (row + 1) * BAND_CELL, BAND_CELL, BAND_CELL),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            });
        }
#pragma warning disable 618
        importer.spritesheet = sheet.ToArray();
#pragma warning restore 618
        importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(sheetPath).OfType<Sprite>()
            .ToDictionary(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)));

        string folder = EnsureFolder(Path.GetDirectoryName(sheetPath).Replace('\\', '/') + "/Tiles/WallOutline");

        string rulePath = $"{folder}/rt_wall_band_{theme}.asset";
        var ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(rulePath);
        if (ruleTile == null)
        {
            ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            AssetDatabase.CreateAsset(ruleTile, rulePath);
        }
        ruleTile.m_DefaultSprite = sprites[BAND_MASKS.Length - 1];
        ruleTile.m_DefaultColliderType = Tile.ColliderType.None;
        ruleTile.m_TilingRules = new List<RuleTile.TilingRule>();
        for (int i = 0; i < BAND_MASKS.Length; i++)
            ruleTile.m_TilingRules.Add(CreateBandRule(BAND_MASKS[i], sprites[i]));
        EditorUtility.SetDirty(ruleTile);

        return rulePath;
    }

    // RuleTile 이웃 순서(기본 3×3): (-1,1) (0,1) (1,1) (-1,0) (1,0) (-1,-1) (0,-1) (1,-1). 상하좌우는 이어짐/끊김을 모두 지정하고,
    // 대각선은 양옆 상하좌우가 둘 다 이어졌을 때만 지정한다(아니면 상관없음).
    private static RuleTile.TilingRule CreateBandRule(string mask, Sprite sprite)
    {
        var parts = mask.Split(' ');
        string ortho = parts[0];
        bool n = ortho.Contains('N'), e = ortho.Contains('E'), s = ortho.Contains('S'), w = ortho.Contains('W');
        bool ne = parts.Contains("ne"), se = parts.Contains("se"), sw = parts.Contains("sw"), nw = parts.Contains("nw");

        int This = RuleTile.TilingRuleOutput.Neighbor.This, NotThis = RuleTile.TilingRuleOutput.Neighbor.NotThis;
        int Diag(bool a, bool b, bool value) => a && b ? (value ? This : NotThis) : 0;

        var rule = new RuleTile.TilingRule
        {
            m_Sprites = new[] { sprite },
            m_ColliderType = Tile.ColliderType.None,
            m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
            m_NeighborPositions = new List<Vector3Int>
            {
                new Vector3Int(-1, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0),
                new Vector3Int(-1, 0, 0), new Vector3Int(1, 0, 0),
                new Vector3Int(-1, -1, 0), new Vector3Int(0, -1, 0), new Vector3Int(1, -1, 0),
            },
            m_Neighbors = new List<int>
            {
                Diag(n, w, nw), n ? This : NotThis, Diag(n, e, ne),
                w ? This : NotThis, e ? This : NotThis,
                Diag(s, w, sw), s ? This : NotThis, Diag(s, e, se),
            },
        };
        return rule;
    }

    public static string BuildAll(LobbyMapLayoutData data)
    {
        var log = new System.Text.StringBuilder("[LobbyMapBuilder] 로비 맵 생성\n");
        foreach (var floor in data.Floors)
        {
            if (floor?.WorldPrefab == null)
                continue;
            log.AppendLine(BuildFloor(data, floor));
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static string BuildFloor(LobbyMapLayoutData data, LobbyMapLayoutData.FloorLayout layout)
    {
        // 1. 웹시안 좌표에서 칸 집합 계산.
        var roomMaterial = new Dictionary<Vector2Int, string>();
        foreach (var room in layout.Rooms)
        {
            for (int y = room.Y; y < room.Y + room.H; y++)
                for (int x = room.X; x < room.X + room.W; x++)
                    roomMaterial[new Vector2Int(x, y)] = room.Material;
        }

        var floorCells = new HashSet<Vector2Int>(roomMaterial.Keys);
        var wallCells = new Dictionary<Vector2Int, int>(); // 값 = 벽 줄(0 = 바닥 바로 위)
        foreach (var cell in floorCells)
        {
            if (floorCells.Contains(cell + Vector2Int.down)) // 웹시안 y는 아래로 증가 → 위쪽 = y-1
                continue;
            for (int row = 0; row < WALL_ROWS; row++)
            {
                var wallCell = new Vector2Int(cell.x, cell.y - 1 - row);
                if (floorCells.Contains(wallCell))
                    break;
                if (!wallCells.TryGetValue(wallCell, out int existing) || row < existing)
                    wallCells[wallCell] = row;
            }
        }

        var partitionCells = new HashSet<Vector2Int>();
        foreach (var partition in layout.Partitions)
        {
            for (int y = partition.Y; y < partition.Y + partition.H; y++)
            {
                var cell = new Vector2Int(partition.X, y);
                if (floorCells.Contains(cell))
                    partitionCells.Add(cell);
            }
        }
        floorCells.ExceptWith(partitionCells);

        var building = new HashSet<Vector2Int>(floorCells);
        building.UnionWith(wallCells.Keys);
        var outlineCells = new HashSet<Vector2Int>(partitionCells);
        foreach (var cell in building)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var neighbor = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (!building.Contains(neighbor))
                        outlineCells.Add(neighbor);
                }
        }

        // 2. 층 가운데(바닥+벽)가 원점이 되도록 옮기고 위아래를 뒤집는다.
        int minX = building.Min(c => c.x), maxX = building.Max(c => c.x);
        int minY = building.Min(c => c.y), maxY = building.Max(c => c.y);
        int centerX = Mathf.FloorToInt((minX + maxX) / 2f), centerY = Mathf.FloorToInt((minY + maxY) / 2f);
        Vector3Int ToUnity(Vector2Int c) => new Vector3Int(c.x - centerX, centerY - c.y, 0);

        // 3. 프리팹 타일맵 칠하기.
        string prefabPath = AssetDatabase.GetAssetPath(layout.WorldPrefab);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var maps = root.GetComponentsInChildren<Tilemap>(true).ToDictionary(t => t.name);
            Tilemap Get(string name) => maps.TryGetValue(name, out var map) ? map : null;
            var floorMap = Get("FloorTilemap");
            var wallMap = Get("WallTilemap");
            var outlineMap = Get("OutlineTilemap");
            var bgMap = Get("BG_Tilemap");
            var placementMap = Get("PlacementTilemap");
            var placementWallMap = Get("PlacementWallTilemap");

            // 배치 칸 표시용 타일은 프리팹에 있던 것을 그대로 쓴다(보이지 않는 타일맵).
            TileBase placementTile = FirstTile(placementMap) ?? FirstTile(placementWallMap);
            TileBase placementWallTile = FirstTile(placementWallMap) ?? placementTile;

            foreach (var map in new[] { floorMap, wallMap, outlineMap, bgMap, placementMap, placementWallMap })
                map?.ClearAllTiles();

            foreach (var cell in floorCells)
            {
                var material = data.FindMaterial(roomMaterial[cell]);
                var tile = material == null ? null : (material.AltTile != null && ((cell.x + cell.y) & 1) == 1 ? material.AltTile : material.Tile);
                floorMap?.SetTile(ToUnity(cell), tile);
                placementMap?.SetTile(ToUnity(cell), placementTile);
            }
            foreach (var pair in wallCells)
            {
                var tile = pair.Value == 0 ? layout.Wall.Bottom : pair.Value == 1 ? layout.Wall.Middle : layout.Wall.Top;
                wallMap?.SetTile(ToUnity(pair.Key), tile);
                placementMap?.SetTile(ToUnity(pair.Key), placementTile);
                placementWallMap?.SetTile(ToUnity(pair.Key), placementWallTile);
            }
            foreach (var cell in outlineCells)
            {
                outlineMap?.SetTile(ToUnity(cell), layout.Outline);
            }
            foreach (var map in maps.Values)
                map.CompressBounds();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return $"  {layout.WorldPrefab.name} ← {layout.Source}: 바닥 {floorCells.Count} · 벽 {wallCells.Count} · 외곽선 {outlineCells.Count} · 칸막이 {partitionCells.Count} · 크기 {maxX - minX + 1}×{maxY - minY + 1}";
    }

    private static TileBase FirstTile(Tilemap map)
    {
        if (map == null)
            return null;
        foreach (var position in map.cellBounds.allPositionsWithin)
        {
            var tile = map.GetTile(position);
            if (tile != null)
                return tile;
        }
        return null;
    }

    private static string EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return path;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        return path;
    }
}
