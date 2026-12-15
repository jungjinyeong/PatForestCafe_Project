#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// 계절 섬 프리팹 생성 (Tools/IngredientIsland/계절 섬 프리팹 생성)
// Project 창에서 계절 폴더(예: Assets/Datas/IngredientIsland/Spring)를 선택하고 실행한다. 여러 개 선택 가능.
// 폴더 구조: {폴더}/Art/*.png + {폴더}/Art/Tracks.json (R&D CloverMotion{계절} 원본과 같은 구성)
// 결과: {폴더}/IslandSeason_{폴더명}.prefab (같은 경로에 덮어써서 GUID 유지)
//       Addressables 그룹 IngredientIsland, 주소 IngredientIsland/IslandSeason_{폴더명} = Season.csv IslandPrefab
// R&D CloverMotion{계절}Builder를 옮긴 것: 파트 배치(Centers)·오프셋 계산식·정렬 순서는 원본 그대로이고,
// 시트는 런타임 Sprite.Create 대신 에디터에서 10×10 Sprite Multiple로 미리 자른다.
public static class IslandSeasonPrefabBuilder
{
    public const string ADDRESS_GROUP = "IngredientIsland";
    public const string ADDRESS_PREFIX = "IngredientIsland/";
    public const string PREFAB_PREFIX = "IslandSeason_";

    private const float PPU = 100f;
    private const int SHEET_GRID = 10;
    private const float REF_HALF_WIDTH = 768f;   // 기준 화면 1536×864의 절반
    private const float REF_HALF_HEIGHT = 432f;

    private static readonly string[] PART_NAMES = { "Ground", "RecipeLab", "Ranch", "Plantation", "Farm", "MilkFactory", "Apiary" };
    private static readonly Vector2[] PART_CENTERS =
    {
        Vector2.zero, new Vector2(-3.46f, 2.92f), new Vector2(-3.42f, .5f),
        new Vector2(-3.425f, -1.445f), new Vector2(4.165f, 1.83f),
        new Vector2(4.05f, .19f), new Vector2(4.05f, -1.41f)
    };

    // 건물 → IngredientFacility.csv Tid. Plantation은 통합형 시설이 정해질 때까지 커피 농장(1005). 차 재배(1004)는 지도에 없음.
    private static readonly Dictionary<string, int> FACILITY_BY_PART = new Dictionary<string, int>
    {
        { "Ranch", 1001 },
        { "MilkFactory", 1002 },
        { "Farm", 1003 },
        { "Plantation", 1005 },
        { "Apiary", 1006 },
    };
    private const string RECIPE_LAB_PART = "RecipeLab";

    [System.Serializable]
    private class Track
    {
        public string name;
        public int parent;
        public int order;
        public float[] x;
        public float[] y;
    }

    [System.Serializable]
    private class Layout
    {
        public Track[] tracks;
    }

    [MenuItem("Tools/IngredientIsland/계절 섬 프리팹 생성")]
    private static void BuildSelected()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[IslandSeasonPrefabBuilder] Play 모드를 종료한 뒤 실행하세요.");
            return;
        }

        var folders = Selection.GetFiltered<DefaultAsset>(SelectionMode.Assets)
            .Select(AssetDatabase.GetAssetPath)
            .Where(AssetDatabase.IsValidFolder)
            .ToList();
        if (folders.Count == 0)
        {
            EditorUtility.DisplayDialog("계절 섬 프리팹 생성", "Project 창에서 계절 폴더(Art/Tracks.json이 있는 폴더)를 선택하세요.", "확인");
            return;
        }

        var built = new List<string>();
        foreach (var folder in folders)
        {
            try
            {
                built.Add(Build(folder));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[IslandSeasonPrefabBuilder] {folder} 실패: {e.Message}\n{e.StackTrace}");
            }
        }

        AssetDatabase.SaveAssets();
        if (built.Count > 0)
            Debug.Log("[IslandSeasonPrefabBuilder] 생성 완료\n" + string.Join("\n", built));
    }

    // 반환: Addressables 주소
    public static string Build(string folder)
    {
        string artFolder = folder + "/Art";
        string tracksPath = artFolder + "/Tracks.json";
        var tracksAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(tracksPath);
        if (tracksAsset == null)
            throw new FileNotFoundException(tracksPath);

        var layout = JsonUtility.FromJson<Layout>(tracksAsset.text);
        if (layout?.tracks == null || layout.tracks.Length == 0)
            throw new IOException("Tracks.json에 트랙이 없습니다: " + tracksPath);

        var partSprites = PART_NAMES.Select(n => ImportPart(artFolder + "/" + n + ".png")).ToArray();
        var sheetFrames = layout.tracks.Select(t => ImportSheet(artFolder + "/" + t.name + ".png")).ToArray();

        string seasonName = Path.GetFileName(folder);
        string prefabName = PREFAB_PREFIX + seasonName;
        string prefabPath = folder + "/" + prefabName + ".prefab";

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(prefabName);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var buildings = new GameObject("Buildings");
            buildings.transform.SetParent(root.transform, false);

            for (int i = 0; i < PART_NAMES.Length; ++i)
            {
                var part = new GameObject(PART_NAMES[i]);
                part.transform.SetParent(i == 0 ? root.transform : buildings.transform, false);
                part.transform.localPosition = PART_CENTERS[i];
                var sr = part.AddComponent<SpriteRenderer>();
                sr.sprite = partSprites[i];
                sr.sortingOrder = i;

                if (i > 0)
                {
                    part.AddComponent<PolygonCollider2D>();
                    var facility = part.AddComponent<IslandFacilityObject>();
                    FACILITY_BY_PART.TryGetValue(PART_NAMES[i], out int tid);
                    facility.EditorSetup(tid, PART_NAMES[i] == RECIPE_LAB_PART);
                }

                for (int k = 0; k < layout.tracks.Length; ++k)
                {
                    var track = layout.tracks[k];
                    if (track.parent != i)
                        continue;
                    if (track.x == null || track.y == null || track.x.Length != IslandFlipbook.FRAME_COUNT || track.y.Length != IslandFlipbook.FRAME_COUNT)
                        throw new IOException($"트랙 좌표가 {IslandFlipbook.FRAME_COUNT}개가 아닙니다: {track.name}");

                    var child = new GameObject(track.name);
                    child.transform.SetParent(part.transform, false);
                    child.AddComponent<SpriteRenderer>().sortingOrder = track.order;

                    var offsets = new Vector2[IslandFlipbook.FRAME_COUNT];
                    for (int j = 0; j < offsets.Length; ++j)
                        offsets[j] = new Vector2((track.x[j] - REF_HALF_WIDTH) / PPU, (REF_HALF_HEIGHT - track.y[j]) / PPU) - PART_CENTERS[i];

                    child.AddComponent<IslandFlipbook>().EditorSetup(sheetFrames[k], offsets);
                }
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (prefab == null)
                throw new IOException("프리팹 저장 실패: " + prefabPath);

            int flipbooks = prefab.GetComponentsInChildren<IslandFlipbook>(true).Length;
            int renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true).Length;
            if (flipbooks != layout.tracks.Length || renderers != PART_NAMES.Length + layout.tracks.Length)
                throw new IOException($"프리팹 검증 실패: 플립북 {flipbooks}, 렌더러 {renderers}");

            string address = RegisterAddress(prefabPath, prefabName);
            Debug.Log($"[IslandSeasonPrefabBuilder] {prefabPath} (플립북 {flipbooks}개) → {address}", prefab);
            return address;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void ApplyCommonTextureSettings(TextureImporter ti)
    {
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = PPU;
        ti.sRGBTexture = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 2048;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
    }

    private static Sprite ImportPart(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
            throw new FileNotFoundException(path);

        ApplyCommonTextureSettings(ti);
        ti.spriteImportMode = SpriteImportMode.Single;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            throw new IOException("스프라이트 임포트 실패: " + path);
        return sprite;
    }

    // 10×10 시트를 Sprite Multiple로 자른다. 프레임 i = 왼쪽 아래부터 오른쪽으로(원본 CloverFlipbook과 같은 순서).
    private static Sprite[] ImportSheet(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
            throw new FileNotFoundException(path);

        ApplyCommonTextureSettings(ti);
        ti.spriteImportMode = SpriteImportMode.Multiple;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();

        ti.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width % SHEET_GRID != 0 || height % SHEET_GRID != 0)
            throw new IOException($"시트 크기가 {SHEET_GRID}의 배수가 아닙니다: {path} ({width}×{height})");

        int w = width / SHEET_GRID;
        int h = height / SHEET_GRID;
        string baseName = Path.GetFileNameWithoutExtension(path);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(ti);
        provider.InitSpriteEditorDataProvider();

        // 다시 만들 때 기존 spriteID를 재사용해 프리팹 참조(fileID)가 유지되게 한다.
        var existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        var rects = new SpriteRect[IslandFlipbook.FRAME_COUNT];
        for (int i = 0; i < rects.Length; ++i)
        {
            string frameName = $"{baseName}_{i:00}";
            rects[i] = new SpriteRect
            {
                name = frameName,
                rect = new Rect(i % SHEET_GRID * w, i / SHEET_GRID * h, w, h),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(.5f, .5f),
                spriteID = existing.TryGetValue(frameName, out var id) ? id : GUID.Generate(),
            };
        }
        provider.SetSpriteRects(rects);

        var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameProvider?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

        provider.Apply();
        ti.SaveAndReimport();

        var byName = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        var frames = new Sprite[rects.Length];
        for (int i = 0; i < rects.Length; ++i)
        {
            if (!byName.TryGetValue(rects[i].name, out frames[i]))
                throw new IOException($"프레임 스프라이트 없음: {rects[i].name}");
        }
        return frames;
    }

    private static string RegisterAddress(string assetPath, string prefabName)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            throw new IOException("AddressableAssetSettings를 찾을 수 없습니다.");

        var group = settings.FindGroup(ADDRESS_GROUP);
        if (group == null)
            group = settings.CreateGroup(ADDRESS_GROUP, false, false, true, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));

        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        var entry = settings.CreateOrMoveEntry(guid, group, false, false);
        entry.address = ADDRESS_PREFIX + prefabName;
        settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true, true);
        return entry.address;
    }
}
#endif
