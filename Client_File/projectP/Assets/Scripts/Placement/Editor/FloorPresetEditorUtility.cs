using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 층 기본 배치(FloorPresetData) 제작 도우미. 가구 테스트 창(FurnitureTestWindow)의 "층 기본 배치" 영역이 쓴다.
// 에셋 위치는 경로를 박지 않고 타입/이름으로 찾는다(FP_{층Tid}).
public static class FloorPresetEditorUtility
{
    // 루트에 WaypointGroup이 붙은 프리팹(층 프리팹 World_*) 목록. 층 번호(Order) 순.
    public static List<(GameObject prefab, int floor)> FindFloorPrefabs()
    {
        var result = new List<(GameObject prefab, int floor)>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var group = prefab != null ? prefab.GetComponent<WaypointGroup>() : null;
            if (group != null)
                result.Add((prefab, group.Order));
        }
        return result.OrderBy(pair => pair.floor).ToList();
    }

    // 이름이 FP_{floor}인 기본 배치 에셋. 없으면 null.
    public static FloorPresetData FindPreset(int floor)
    {
        string assetName = FloorPresetData.ASSET_PREFIX + floor;
        foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(FloorPresetData)} {assetName}"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == assetName)
                return AssetDatabase.LoadAssetAtPath<FloorPresetData>(path);
        }
        return null;
    }

    // 저장 위치를 물어 FP_{floor} 에셋을 만든다. 다른 기본 배치 에셋이 있으면 그 폴더에서 대화상자를 연다. 취소하면 null.
    public static FloorPresetData CreatePreset(int floor)
    {
        string folder = "Assets";
        string existingGuid = AssetDatabase.FindAssets($"t:{nameof(FloorPresetData)}").FirstOrDefault();
        if (!string.IsNullOrEmpty(existingGuid))
            folder = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(existingGuid))?.Replace('\\', '/') ?? folder;

        string path = EditorUtility.SaveFilePanelInProject("층 기본 배치 저장", FloorPresetData.ASSET_PREFIX + floor, "asset",
            "층 기본 배치 에셋을 저장할 위치를 고르세요. 이름은 FP_{층Tid}여야 게임이 찾습니다.", folder);
        if (string.IsNullOrEmpty(path))
            return null;

        var preset = ScriptableObject.CreateInstance<FloorPresetData>();
        preset.Floor = floor;
        AssetDatabase.CreateAsset(preset, path);
        AssetDatabase.SaveAssets();
        return preset;
    }

    // 지금 그 층에 놓인 가구/바닥타일을 에셋에 쓴다(Play 중). 인스펙터에서 켜 둔 고정 체크는 같은 가구·같은 칸이면 이어받는다.
    public static void Capture(FloorPresetData preset, int floor)
    {
        var placement = GameInstance.Model.Placement;
        var fixedKeys = new HashSet<(int tid, bool isSub, Vector2Int cell)>(
            preset.Furniture.Where(e => e.Fixed).Select(e => (e.Tid, e.IsSub, e.Cell)));

        Undo.RecordObject(preset, "층 기본 배치 저장");
        preset.Floor = floor;
        preset.Furniture = placement.GetAllPlacements()
            .Where(pair => pair.Value.Floor == floor)
            .OrderBy(pair => pair.Key)
            .Select(pair => new FloorPresetData.FurnitureEntry
            {
                Tid = pair.Value.Tid,
                IsSub = pair.Value.IsSub,
                Cell = pair.Value.Cell,
                Direction = pair.Value.Direction,
                FlipX = pair.Value.FlipX,
                AssignedDessertTid = pair.Value.AssignedDessertTid,
                ColorIndex = pair.Value.ColorIndex,
                // 고정 여부는 에셋(인스펙터)이 기준이다 — 씬에 깔린 고정 상태를 따르면 인스펙터에서 끈 체크가 저장 때 되살아난다.
                Fixed = fixedKeys.Contains((pair.Value.Tid, pair.Value.IsSub, pair.Value.Cell)),
            })
            .ToList();
        preset.FloorTiles = placement.GetAllFloorTiles()
            .Where(t => t.floor == floor)
            .Select(t => new FloorPresetData.FloorTileEntry { Cell = t.cell, Tid = t.tid })
            .ToList();

        EditorUtility.SetDirty(preset);
        AssetDatabase.SaveAssets();

        string expectedName = FloorPresetData.ASSET_PREFIX + floor;
        if (preset.name != expectedName)
            Debug.LogWarning($"[FloorPreset] 에셋 이름이 '{preset.name}'입니다. 게임은 '{expectedName}'을 찾으니 이름을 바꾸세요.", preset);

        Debug.Log($"[FloorPreset] {floor}층 기본 배치 저장: 가구 {preset.Furniture.Count}개, 바닥 칸 {preset.FloorTiles.Count}개.", preset);
    }

    // 에셋이 다른 층 것이면(내용이 있을 때만) 계속할지 묻는다. 계속하면 true.
    public static bool ConfirmFloorMatch(FloorPresetData preset, int floor, string action)
    {
        if (preset == null || preset.Floor == floor || (preset.Furniture.Count == 0 && preset.FloorTiles.Count == 0))
            return true;

        return EditorUtility.DisplayDialog("층 기본 배치",
            $"'{preset.name}'은 {preset.Floor}층 에셋인데 지금 띄운 층은 {floor}층입니다.\n그래도 {action}할까요?", action, "취소");
    }

    // 그 층을 비우고 에셋 내용을 다시 깐다(Play 중). 반환값 = 놓은 가구 수 + 칠한 바닥 칸 수.
    public static int Load(FloorPresetData preset, int floor)
    {
        var placement = GameInstance.Model.Placement;
        placement.ClearFloorPlacements(floor, includeFixed: true);
        return placement.ApplyFloorPreset(preset, floor, grant: true);
    }
}
