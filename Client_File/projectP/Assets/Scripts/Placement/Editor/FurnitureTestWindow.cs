using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 가구 테스트 창. 두 탭으로 나뉜다.
// - 아트 설정 테스트: 아트 설정(FurnitureVisualData)을 고르고 바로 편집하면서, 가구 테스트 씬(Scenes/FurnitureTest)에서
//   실제 배치 시스템으로 놓아 보고 4방향/칸을 확인한다.
// - 층 기본 배치: 층 목록에서 층을 눌러 테스트 씬에 띄우고(필요하면 씬 열기·Play까지 자동), 배치한 뒤 FP_{층Tid} 에셋으로 저장한다.
// 테스트 씬은 세이브를 저장하지 않는다(GameModeFurnitureTest). 맨 위 상태줄에 씬·Play·띄운 층·저장 여부를 보여 준다.
public class FurnitureTestWindow : OdinEditorWindow
{
    private const string TEST_SCENE_PATH = "Assets/Scenes/FurnitureTest.unity";
    private const string TABS = "Tabs";
    private const string TAB_VISUAL = "아트 설정 테스트";
    private const string TAB_FLOOR = "층 기본 배치";
    // Play 진입(도메인 리로드)을 건너 기억해야 하는 '띄울 층 프리팹' GUID.
    private const string PENDING_FLOOR_KEY = "FurnitureTestWindow.PendingFloorPrefab";
    private const float DIRTY_CHECK_INTERVAL = 0.5f;

    [MenuItem("Tools/Furniture/가구 테스트 창")]
    private static void OpenWindow()
    {
        var window = GetWindow<FurnitureTestWindow>();
        window.titleContent = new GUIContent("가구 테스트");
        window.Show();
    }

    #region 상태줄

    [OnInspectorGUI, PropertyOrder(-100)]
    private void DrawStatusBar()
    {
        bool isTestScene = EditorSceneManager.GetActiveScene().path == TEST_SCENE_PATH;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();

        string sceneLabel = isTestScene ? "테스트 씬" : $"{EditorSceneManager.GetActiveScene().name} (테스트 씬 아님)";
        string playLabel = IsTestPlaying ? "● Play 중" : IsPlaying ? "● Play 중 (다른 씬)" : "○ 정지";
        GUILayout.Label($"{sceneLabel}   {playLabel}", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();

        if (!IsPlaying)
        {
            if (!isTestScene && GUILayout.Button("테스트 씬 열기", GUILayout.Width(100)))
                OpenTestScene();
            if (GUILayout.Button("▶ Play", GUILayout.Width(70)))
                StartPlay();
        }
        else if (GUILayout.Button("■ 정지", GUILayout.Width(70)))
        {
            // 버튼 안에서 Play를 끄면 레이아웃이 깨지므로 다음 틱에 처리한다.
            EditorApplication.delayCall += StopPlay;
        }

        EditorGUILayout.EndHorizontal();

        if (HasStage)
        {
            string stage = $"띄운 층: {GetFloorName(StageFloor)} (Tid {StageFloor})";
            string preset = mPreset != null ? $"   에셋: {mPreset.name}" : "   에셋: 없음";
            GUILayout.Label(stage + preset);
            if (mIsStageDirty)
                SirenixEditorGUI.WarningMessageBox("저장하지 않은 변경이 있습니다 (지금 배치가 기본 배치 에셋과 다릅니다).");
        }
        else if (SessionState.GetString(PENDING_FLOOR_KEY, string.Empty).Length > 0)
        {
            GUILayout.Label("층을 띄우는 중… (Play 시작을 기다리는 중)");
        }

        EditorGUILayout.EndVertical();
    }

    private void OpenTestScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(TEST_SCENE_PATH);
    }

    // 테스트 씬이 아니면 먼저 테스트 씬을 연 뒤 Play를 시작한다. 씬 저장을 취소하면 false.
    private bool StartPlay()
    {
        if (EditorSceneManager.GetActiveScene().path != TEST_SCENE_PATH)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(TEST_SCENE_PATH);
        }

        EditorApplication.isPlaying = true;
        return true;
    }

    private void StopPlay()
    {
        if (!ConfirmDiscardStage("Play를 정지"))
            return;

        // 이미 물어봤으니 Play 종료 시점(OnPlayModeStateChanged)에 다시 묻지 않는다.
        mSkipExitPrompt = true;
        EditorApplication.isPlaying = false;
    }

    #endregion

    #region 아트 설정 테스트

    [TabGroup(TABS, TAB_VISUAL)]
    [LabelText("아트 설정"), ValueDropdown(nameof(GetVisualDropdown)), AssetsOnly]
    [PropertyTooltip("테스트할 가구 아트 설정(FurnitureVisualData). 목록은 프로젝트 안의 모든 아트 설정이다.\n프로젝트 창에서 아트 설정을 클릭해도 바뀐다.")]
    [OnValueChanged(nameof(RefreshLinkStatus))]
    [SerializeField] private FurnitureVisualData mSelected;

    // 선택이 바뀔 때만 CSV를 다시 읽는다(창은 계속 다시 그려지므로).
    private string mLinkStatus;

    [TabGroup(TABS, TAB_VISUAL)]
    [ShowInInspector, LabelText("CSV 연결"), DisplayAsString(false), ShowIf(nameof(HasSelected))]
    [PropertyTooltip("이 아트 설정의 주소(FurnitureVisual/에셋명)를 VisualPath로 쓰는 Furniture.csv / SubFurniture.csv 행.\n" +
                     "연결되지 않으면 테스트 씬에서 그림/회전만 확인할 수 있다(칸 점유 없음).")]
    private string LinkStatus => mLinkStatus;

    [TabGroup(TABS, TAB_VISUAL)]
    [InfoBox("Play 중에 테스트 씬에서만 쓸 수 있습니다. 위 상태줄의 ▶ Play를 누르세요.", InfoMessageType.Info, nameof(IsNotTestPlaying))]
    [HorizontalGroup(TABS + "/" + TAB_VISUAL + "/Test")]
    [Button("배치해 보기", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    [PropertyTooltip("고른 가구를 꺼내 마우스로 들고 있게 한다.\nLMB 놓기 · RMB 취소 · R 회전 · 놓은 가구를 LMB로 다시 집기.")]
    private void Spawn()
    {
        GameModeFurnitureTest.Current.Spawn(mSelected);
        FocusGameView();
    }

    [HorizontalGroup(TABS + "/" + TAB_VISUAL + "/Test")]
    [Button("4방향 보기", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    [PropertyTooltip("회전 방식에서 나올 수 있는 모든 방향을 격자 아래에 나란히 띄운다.\n일반 가구 = Down/Right/Up/Left, 벽가구 = 원본/반전, 바닥타일 = 4방향(+좌우반전 포함이면 반전 4방향).")]
    private void ShowAllDirections()
    {
        GameModeFurnitureTest.Current.ShowAllDirections(mSelected);
    }

    [HorizontalGroup(TABS + "/" + TAB_VISUAL + "/Tools")]
    [Button("그림 새로고침"), EnableIf(nameof(IsTestPlaying))]
    [PropertyTooltip("아트 설정의 그림을 다시 읽어 적용한다. Inspector에서 값을 바꾸면 자동으로 새로고침되므로 보통은 누를 필요가 없다.\n이미 놓은 가구는 방향/칸을 그대로 둔다 — 회전 방식을 바꿨으면 새로 꺼내거나 4방향 보기로 확인한다.")]
    private void RefreshVisuals()
    {
        GameModeFurnitureTest.Current.RefreshVisuals();
    }

    [HorizontalGroup(TABS + "/" + TAB_VISUAL + "/Tools")]
    [Button("모두 지우기"), EnableIf(nameof(IsTestPlaying))]
    [PropertyTooltip("테스트로 놓은 가구, 미리보기, 4방향 진열을 모두 치운다.")]
    private void ClearAll()
    {
        GameModeFurnitureTest.Current.ClearAll();
    }

    [TabGroup(TABS, TAB_VISUAL)]
    [ShowInInspector, LabelText("칸 표시")]
    [PropertyTooltip("모든 가구의 칸을 Scene 뷰(Game 뷰는 Gizmos를 켰을 때)에 그린다.\n흰색 = 차지하는 칸, 파란색 = 손님이 서는 칸, 빨간색 = 비워둘 칸.")]
    private bool ShowCells
    {
        get => PlaceableObject.AlwaysDrawCellGizmos;
        set
        {
            PlaceableObject.AlwaysDrawCellGizmos = value;
            SceneView.RepaintAll();
        }
    }

    [TabGroup(TABS, TAB_VISUAL)]
    [ShowInInspector, HideLabel, ShowIf(nameof(HasSelected))]
    [InlineEditor(InlineEditorObjectFieldModes.Hidden)]
    private FurnitureVisualData SelectedEditor
    {
        get => mSelected;
        set { }
    }

    [TabGroup(TABS, TAB_VISUAL)]
    [FoldoutGroup(TABS + "/" + TAB_VISUAL + "/새 아트 설정 만들기")]
    [LabelText("이름"), PropertyTooltip("에셋 이름은 FV_{이름}이 된다. 주소 FurnitureVisual/FV_{이름}으로 자동 등록된다.")]
    [SerializeField] private string mNewName;

    [FoldoutGroup(TABS + "/" + TAB_VISUAL + "/새 아트 설정 만들기")]
    [LabelText("폴더"), ValueDropdown(nameof(GetVisualFolders))]
    [PropertyTooltip("Tiles = 바닥·벽 타일, Display = 매장 진열 가구, Dining = 테라스 테이블·의자.")]
    [SerializeField] private string mNewFolder = "Display";

    [FoldoutGroup(TABS + "/" + TAB_VISUAL + "/새 아트 설정 만들기")]
    [Button("만들기"), EnableIf(nameof(CanCreate))]
    [PropertyTooltip("새 아트 설정을 만들고 바로 선택한다. 같은 이름이 있으면 만들지 않는다.")]
    private void CreateVisual()
    {
        string folder = $"{FurnitureVisualDataTool.VISUAL_ROOT}/{mNewFolder}";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(FurnitureVisualDataTool.VISUAL_ROOT, mNewFolder);

        string path = $"{folder}/FV_{mNewName.Trim()}.asset";
        if (AssetDatabase.LoadAssetAtPath<FurnitureVisualData>(path) != null)
        {
            Debug.LogWarning($"[FurnitureTestWindow] 이미 있는 아트 설정입니다: {path}");
            return;
        }

        var visual = CreateInstance<FurnitureVisualData>();
        AssetDatabase.CreateAsset(visual, path);
        AssetDatabase.SaveAssets();

        mSelected = visual;
        mNewName = string.Empty;
        RefreshLinkStatus();
        EditorGUIUtility.PingObject(visual);
    }

    #endregion

    #region 층 기본 배치

    // 층 목록: 층마다 [띄우기] 한 번으로 테스트 씬 열기 → Play → 층 띄우기 → FP 깔기까지 한다.
    [TabGroup(TABS, TAB_FLOOR)]
    [OnInspectorGUI]
    private void DrawFloorList()
    {
        mFloorPrefabs ??= FloorPresetEditorUtility.FindFloorPrefabs();

        SirenixEditorGUI.BeginBox("층 목록");
        foreach (var (prefab, floor) in mFloorPrefabs)
        {
            if (prefab == null)
                continue;

            bool isStaged = HasStage && StageFloor == floor;
            var preset = GetCachedPreset(floor);
            string presetLabel = preset != null ? $"FP_{floor}  가구 {preset.Furniture.Count} · 바닥 {preset.FloorTiles.Count}" : "FP 없음";
            bool isTerrace = prefab.GetComponent<WaypointGroup>() is { IsTerraceZone: true };

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(isStaged ? "▶" : "", GUILayout.Width(14));
            GUILayout.Label($"{floor}: {prefab.name}", isStaged ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(130));
            GUILayout.Label(isTerrace ? "테라스" : "매장", GUILayout.Width(45));
            GUILayout.Label(presetLabel, preset != null ? EditorStyles.label : EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();

            using (new EditorGUI.DisabledScope(IsPlaying && !IsTestPlaying))
            {
                if (GUILayout.Button(isStaged ? "다시 띄우기" : "띄우기", GUILayout.Width(80)))
                {
                    var target = prefab;
                    EditorApplication.delayCall += () => RequestLoadFloor(target);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        if (IsPlaying && !IsTestPlaying)
            GUILayout.Label("다른 씬에서 Play 중입니다. 정지한 뒤 띄울 수 있습니다.", EditorStyles.miniLabel);
        SirenixEditorGUI.EndBox();
    }

    [TabGroup(TABS, TAB_FLOOR)]
    [LabelText("기본 배치 에셋"), AssetsOnly]
    [PropertyTooltip("층을 띄우면 FP_{층Tid} 에셋을 자동으로 찾는다. 없으면 저장할 때 새로 만든다.\n아래에서 항목마다 Fixed(옮기기/철거 불가)를 켤 수 있다.")]
    [InlineEditor(InlineEditorObjectFieldModes.Foldout)]
    [SerializeField] private FloorPresetData mPreset;

    // 띄운 층에 매장/테라스 필수 시설이 빠지면 경고한다(빠진 채 저장하면 첫 실행·해금 때 게임이 가까운 빈 칸에 임의로 채운다).
    [TabGroup(TABS, TAB_FLOOR)]
    [OnInspectorGUI]
    private void DrawMissingFacilityWarning()
    {
        if (HasMissingFacilities)
            SirenixEditorGUI.WarningMessageBox(MissingFacilityMessage);
    }

    [TabGroup(TABS, TAB_FLOOR)]
    [HorizontalGroup(TABS + "/" + TAB_FLOOR + "/PresetButtons")]
    [Button("현재 배치 → 저장", ButtonSizes.Medium), EnableIf(nameof(HasStage)), GUIColor(nameof(SaveButtonColor))]
    [PropertyTooltip("띄운 층에 지금 놓인 가구·바닥타일·벽지를 에셋에 쓴다. 에셋이 없으면 FP_{층Tid}로 새로 만든다.\n인스펙터에서 켜 둔 Fixed는 같은 가구·같은 칸이면 유지된다.")]
    private void SavePreset()
    {
        TrySaveStage(askMissingFacilities: true);
    }

    [HorizontalGroup(TABS + "/" + TAB_FLOOR + "/PresetButtons")]
    [Button("에셋 → 다시 깔기", ButtonSizes.Medium), EnableIf(nameof(CanReloadPreset))]
    [PropertyTooltip("띄운 층을 비우고 에셋 내용을 다시 깐다. 저장하지 않은 배치는 사라진다.")]
    private void ReloadPreset()
    {
        if (!ConfirmDiscardStage("에셋을 다시 깔기", offerSave: false))
            return;
        if (FloorPresetEditorUtility.ConfirmFloorMatch(mPreset, StageFloor, "깔기"))
            FloorPresetEditorUtility.Load(mPreset, StageFloor);
        RefreshDirty();
    }

    [HorizontalGroup(TABS + "/" + TAB_FLOOR + "/PresetButtons")]
    [Button("층 비우기", ButtonSizes.Medium), EnableIf(nameof(HasStage))]
    [PropertyTooltip("띄운 층의 가구(고정 포함)와 바닥타일을 모두 치운다. 에셋은 바뀌지 않는다.")]
    private void ClearFloor()
    {
        GameInstance.Model.Placement.ClearFloorPlacements(StageFloor, includeFixed: true);
        RefreshDirty();
    }

    [HorizontalGroup(TABS + "/" + TAB_FLOOR + "/PresetButtons")]
    [Button("층 닫기", ButtonSizes.Medium), EnableIf(nameof(HasStage))]
    [PropertyTooltip("띄운 층과 그 위에 놓은 가구를 치우고 테스트 영역으로 돌아간다.")]
    private void UnloadFloor()
    {
        if (!ConfirmDiscardStage("층을 닫기"))
            return;

        GameModeFurnitureTest.Current.UnloadFloorStage();
        RefreshDirty();
    }

    // 층 목록의 [띄우기]. Play 중(테스트 씬)이면 바로 띄우고, 아니면 테스트 씬을 열고 Play를 시작한 뒤 준비되면 띄운다.
    private void RequestLoadFloor(GameObject floorPrefab)
    {
        if (floorPrefab == null)
            return;

        if (IsTestPlaying)
        {
            if (ConfirmDiscardStage("다른 층을 띄우기"))
                LoadFloorNow(floorPrefab);
            return;
        }

        if (IsPlaying)
            return;

        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(floorPrefab));
        SessionState.SetString(PENDING_FLOOR_KEY, guid);
        if (!StartPlay())
            SessionState.EraseString(PENDING_FLOOR_KEY);
    }

    private void LoadFloorNow(GameObject floorPrefab)
    {
        if (!GameModeFurnitureTest.Current.LoadFloorStage(floorPrefab))
            return;

        int floor = StageFloor;
        mPreset = FloorPresetEditorUtility.FindPreset(floor);
        if (mPreset != null)
            FloorPresetEditorUtility.Load(mPreset, floor);
        RefreshDirty();
        FocusGameView();
    }

    // Play가 준비되면(GameModeFurnitureTest.IsReady) 예약해 둔 층을 띄운다. Play 진입 중 도메인 리로드가 있어 SessionState로 기억한다.
    private void TryLoadPendingFloor()
    {
        string guid = SessionState.GetString(PENDING_FLOOR_KEY, string.Empty);
        if (guid.Length == 0)
            return;

        if (!IsPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            // Play가 시작되지 않았으면(취소 등) 예약을 버린다.
            SessionState.EraseString(PENDING_FLOOR_KEY);
            return;
        }

        if (!IsTestPlaying)
            return;

        // 층을 띄우는 건 다음 프레임에 처리될 수 있어(이전 층 파괴) 여기서 바로 한다 — 예약은 먼저 지운다.
        SessionState.EraseString(PENDING_FLOOR_KEY);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        if (prefab != null)
            LoadFloorNow(prefab);
    }

    // 저장하지 않은 변경이 있으면 묻는다. offerSave면 [저장 후 계속]도 준다. 계속해도 되면 true.
    private bool ConfirmDiscardStage(string action, bool offerSave = true)
    {
        RefreshDirty();
        if (!mIsStageDirty)
            return true;

        string message = $"{GetFloorName(StageFloor)} 배치에 저장하지 않은 변경이 있습니다.\n{action} 전에 어떻게 할까요?";
        if (!offerSave)
            return EditorUtility.DisplayDialog("층 기본 배치", message, "버리고 계속", "취소");

        int choice = EditorUtility.DisplayDialogComplex("층 기본 배치", message, "저장 후 계속", "취소", "버리고 계속");
        if (choice == 1)
            return false;
        if (choice == 0)
            return TrySaveStage(askMissingFacilities: true);
        return true;
    }

    // 띄운 층의 배치를 기본 배치 에셋에 쓴다. 에셋 만들기·층 확인·필수 시설 확인을 취소하면 false.
    private bool TrySaveStage(bool askMissingFacilities)
    {
        int floor = StageFloor;
        if (floor <= 0)
            return false;

        if (mPreset == null)
            mPreset = FloorPresetEditorUtility.FindPreset(floor) ?? FloorPresetEditorUtility.CreatePreset(floor);
        if (mPreset == null || !FloorPresetEditorUtility.ConfirmFloorMatch(mPreset, floor, "저장"))
            return false;

        if (askMissingFacilities && HasMissingFacilities && !EditorUtility.DisplayDialog("층 기본 배치",
                MissingFacilityMessage + "\n그래도 저장할까요?", "저장", "취소"))
            return false;

        FloorPresetEditorUtility.Capture(mPreset, floor);
        mPresetCache.Remove(floor);
        RefreshDirty();
        return true;
    }

    #endregion

    #region 저장 안 한 변경

    private bool mIsStageDirty;
    private double mNextDirtyCheckTime;
    private bool mSkipExitPrompt;

    // 띄운 층의 지금 배치가 기본 배치 에셋(없으면 빈 배치)과 다른지. 저장(Capture)과 같은 항목으로 비교한다(Fixed는 에셋 쪽 설정이라 제외).
    private void RefreshDirty()
    {
        mNextDirtyCheckTime = EditorApplication.timeSinceStartup + DIRTY_CHECK_INTERVAL;
        mIsStageDirty = HasStage && !IsStageMatchingPreset(StageFloor);
    }

    private bool IsStageMatchingPreset(int floor)
    {
        var placement = GameInstance.Model.Placement;
        var preset = mPreset != null && mPreset.Floor == floor ? mPreset : null;

        var current = placement.GetAllPlacements()
            .Where(pair => pair.Value.Floor == floor)
            .Select(pair => ToKey(pair.Value.Tid, pair.Value.IsSub, pair.Value.Cell, pair.Value.Direction, pair.Value.FlipX, pair.Value.AssignedDessertTid))
            .OrderBy(key => key)
            .ToList();
        var saved = (preset != null ? preset.Furniture : new List<FloorPresetData.FurnitureEntry>())
            .Where(entry => entry != null && entry.Tid > 0)
            .Select(entry => ToKey(entry.Tid, entry.IsSub, entry.Cell, entry.Direction, entry.FlipX, entry.AssignedDessertTid))
            .OrderBy(key => key)
            .ToList();
        if (!current.SequenceEqual(saved))
            return false;

        var currentTiles = new HashSet<(Vector2Int, int)>(placement.GetAllFloorTiles().Where(t => t.floor == floor).Select(t => (t.cell, t.tid)));
        var savedTiles = new HashSet<(Vector2Int, int)>((preset != null ? preset.FloorTiles : new List<FloorPresetData.FloorTileEntry>())
            .Where(t => t != null && t.Tid > 0).Select(t => (t.Cell, t.Tid)));
        return currentTiles.SetEquals(savedTiles);
    }

    private static string ToKey(int tid, bool isSub, Vector2Int cell, CTable.eFurnitureDirection direction, bool flipX, int dessertTid)
    {
        return $"{(isSub ? 'S' : 'F')}{tid}@{cell.x},{cell.y}/{direction}/{flipX}/{dessertTid}";
    }

    // 에디터 툴바로 Play를 멈출 때도 저장 안 한 변경을 놓치지 않게 묻는다(취소는 못 하므로 저장/버리기만).
    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode)
            return;

        bool skip = mSkipExitPrompt;
        mSkipExitPrompt = false;
        if (skip || !IsTestPlaying)
            return;

        RefreshDirty();
        if (mIsStageDirty && EditorUtility.DisplayDialog("층 기본 배치",
                $"{GetFloorName(StageFloor)} 배치에 저장하지 않은 변경이 있습니다.\nPlay가 끝나면 사라집니다. 저장할까요?", "저장", "버리기"))
            TrySaveStage(askMissingFacilities: false);
        mIsStageDirty = false;
    }

    private Color SaveButtonColor => mIsStageDirty ? new Color(1f, 0.85f, 0.4f) : Color.white;

    #endregion

    private List<(GameObject prefab, int floor)> mFloorPrefabs;
    // 층 목록이 다시 그릴 때마다 에셋을 찾지 않도록 FP_{층} 검색 결과를 기억한다(저장·프로젝트 변경 때 비운다).
    private readonly Dictionary<int, FloorPresetData> mPresetCache = new Dictionary<int, FloorPresetData>();

    private FloorPresetData GetCachedPreset(int floor)
    {
        if (!mPresetCache.TryGetValue(floor, out var preset))
        {
            preset = FloorPresetEditorUtility.FindPreset(floor);
            mPresetCache[floor] = preset;
        }
        return preset;
    }

    private void OnProjectChanged()
    {
        mPresetCache.Clear();
        mFloorPrefabs = null;
    }

    private int StageFloor => IsTestPlaying ? GameModeFurnitureTest.Current.StageFloor : 0;
    private bool HasStage => StageFloor > 0;
    private bool CanReloadPreset => HasStage && mPreset != null;

    private List<CTable.eFurnitureType> GetMissingFacilities()
    {
        if (!HasStage)
            return new List<CTable.eFurnitureType>();
        return GameInstance.Model.Placement.GetMissingRequiredFacilities(StageFloor, GameModeFurnitureTest.Current.IsStageTerrace);
    }

    private bool HasMissingFacilities => GetMissingFacilities().Count > 0;

    private string MissingFacilityMessage
    {
        get
        {
            var missing = GetMissingFacilities();
            if (missing.Count == 0)
                return string.Empty;

            string role = GameModeFurnitureTest.Current.IsStageTerrace ? "테라스" : "매장";
            string names = string.Join(", ", missing.Select(PlacementModel.GetFacilityTypeName));
            return $"{role} 필수 시설이 빠졌습니다: {names}\n손님 등장·결제·층 이동·퇴장에 필요합니다. 빠진 채 저장하면 게임이 가까운 빈 칸에 임의로 놓습니다.";
        }
    }

    private static string GetFloorName(int floor)
    {
        return GameInstance.Model?.Floor != null ? GameInstance.Model.Floor.GetName(floor) : floor.ToString();
    }

    private bool IsPlaying => EditorApplication.isPlaying;
    private bool HasSelected => mSelected != null;
    private bool IsTestPlaying => EditorApplication.isPlaying && GameModeFurnitureTest.Current != null && GameModeFurnitureTest.Current.IsReady;
    private bool IsNotTestPlaying => !IsTestPlaying;
    private bool CanTest => IsTestPlaying && mSelected != null;
    private bool CanCreate => !string.IsNullOrWhiteSpace(mNewName) && !string.IsNullOrEmpty(mNewFolder);

    protected override void OnEnable()
    {
        base.OnEnable();
        RefreshLinkStatus();
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.projectChanged += OnProjectChanged;
    }

    protected override void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.projectChanged -= OnProjectChanged;
        base.OnDisable();
    }

    // 창이 포커스가 없어도 예약한 층 띄우기와 저장 여부 확인이 돌도록 에디터 업데이트에서 처리한다.
    private void OnEditorUpdate()
    {
        TryLoadPendingFloor();

        if (EditorApplication.timeSinceStartup >= mNextDirtyCheckTime)
        {
            bool wasDirty = mIsStageDirty;
            RefreshDirty();
            if (wasDirty != mIsStageDirty)
                Repaint();
        }
    }

    private void RefreshLinkStatus()
    {
        var links = FurnitureVisualDataTool.FindCsvLinks(mSelected);
        mLinkStatus = links.Count > 0 ? string.Join("\n", links) : "미연결";
    }

    // 프로젝트 창에서 아트 설정을 클릭하면 창의 선택도 따라간다(드롭다운을 다시 열지 않아도 되게).
    private void OnSelectionChange()
    {
        if (Selection.activeObject is FurnitureVisualData visual && visual != mSelected)
        {
            mSelected = visual;
            RefreshLinkStatus();
            Repaint();
        }
    }

    private void OnInspectorUpdate()
    {
        // Play 시작/정지에 따라 버튼 활성 상태가 바뀌므로 주기적으로 다시 그린다.
        Repaint();
    }

    private static IEnumerable<ValueDropdownItem<FurnitureVisualData>> GetVisualDropdown()
    {
        return AssetDatabase.FindAssets("t:FurnitureVisualData")
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(path => new ValueDropdownItem<FurnitureVisualData>(ToDropdownLabel(path), AssetDatabase.LoadAssetAtPath<FurnitureVisualData>(path)));
    }

    // 하위 폴더별로 묶어 보여 준다(예: "Display/FV_Table").
    private static string ToDropdownLabel(string path)
    {
        string root = FurnitureVisualDataTool.VISUAL_ROOT + "/";
        string label = path.StartsWith(root) ? path.Substring(root.Length) : path;
        return Path.ChangeExtension(label, null);
    }

    private static IEnumerable<string> GetVisualFolders()
    {
        var folders = new List<string> { "Tiles", "Display", "Dining" };
        if (AssetDatabase.IsValidFolder(FurnitureVisualDataTool.VISUAL_ROOT))
        {
            foreach (string sub in AssetDatabase.GetSubFolders(FurnitureVisualDataTool.VISUAL_ROOT))
            {
                string name = Path.GetFileName(sub);
                if (!folders.Contains(name))
                    folders.Add(name);
            }
        }
        return folders;
    }

    // 버튼을 누른 뒤 바로 마우스로 들고 움직일 수 있게 Game 뷰로 포커스를 옮긴다.
    private static void FocusGameView()
    {
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType != null)
            FocusWindowIfItsOpen(gameViewType);
    }
}
