#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

// 씬 바로가기 툴 — 프로젝트의 모든 씬을 목록으로 보여주고 클릭 한 번으로 열기/추가 열기/플레이한다.
// 씬 경로를 코드에 박지 않고 AssetDatabase 검색으로 찾으므로 씬이 추가·이동돼도 자동 반영된다.
// 즐겨찾기는 씬 GUID로 UserSettings(EditorUserSettings)에 저장 — 개인 설정이라 커밋되지 않는다.
public class SceneShortcutTool : EditorWindow
{
    private const string FAVORITE_KEY = "SceneShortcutTool.Favorites";
    private const string SHOW_ALL_KEY = "SceneShortcutTool.ShowAll";

    // 기본 목록에서 숨길 폴더(서드파티·복구 씬). "전체 표시"를 켜면 보인다.
    private static readonly string[] HIDDEN_FOLDERS = { "Assets/Plugins/", "Assets/_Recovery/" };

    private class SceneEntry
    {
        public string Guid;
        public string Path;
        public string Name;
        public string Folder;
    }

    private readonly List<SceneEntry> mScenes = new List<SceneEntry>();
    private readonly HashSet<string> mFavorites = new HashSet<string>();
    private string mSearch = string.Empty;
    private bool mShowAll;
    private Vector2 mScroll;

    private GUIStyle mActiveStyle;

    [MenuItem("Tools/Scene/씬 바로가기")]
    private static void OpenWindow()
    {
        var window = GetWindow<SceneShortcutTool>("씬 바로가기");
        window.minSize = new Vector2(320, 200);
        window.Show();
    }

    private void OnEnable()
    {
        mShowAll = EditorUserSettings.GetConfigValue(SHOW_ALL_KEY) == "1";
        LoadFavorites();
        RefreshScenes();
        EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
    }

    private void OnDisable()
    {
        EditorSceneManager.activeSceneChangedInEditMode -= OnActiveSceneChanged;
    }

    // 씬 추가/삭제/이름 변경 시 목록 갱신
    private void OnProjectChange()
    {
        RefreshScenes();
        Repaint();
    }

    private void OnActiveSceneChanged(Scene prev, Scene next)
    {
        Repaint();
    }

    private void OnGUI()
    {
        if (mActiveStyle == null)
            mActiveStyle = new GUIStyle(EditorStyles.miniButtonLeft) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

        DrawToolbar();

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            EditorGUILayout.HelpBox("Play 중에는 씬을 열 수 없습니다. (선택/위치 표시만 가능)", MessageType.Info);

        string activePath = UnitySceneManager.GetActiveScene().path;
        IEnumerable<SceneEntry> filtered = mScenes.Where(IsVisible);

        mScroll = EditorGUILayout.BeginScrollView(mScroll);

        List<SceneEntry> favorites = filtered.Where(s => mFavorites.Contains(s.Guid)).ToList();
        if (favorites.Count > 0)
        {
            EditorGUILayout.LabelField("즐겨찾기", EditorStyles.boldLabel);
            foreach (SceneEntry entry in favorites)
                DrawRow(entry, activePath);
            EditorGUILayout.Space(6);
        }

        // 나머지는 폴더별로 묶어서 표시
        foreach (IGrouping<string, SceneEntry> group in filtered.Where(s => !mFavorites.Contains(s.Guid)).GroupBy(s => s.Folder))
        {
            EditorGUILayout.LabelField(group.Key, EditorStyles.boldLabel);
            foreach (SceneEntry entry in group)
                DrawRow(entry, activePath);
            EditorGUILayout.Space(4);
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        mSearch = EditorGUILayout.TextField(mSearch, EditorStyles.toolbarSearchField);

        bool showAll = GUILayout.Toggle(mShowAll, "전체 표시", EditorStyles.toolbarButton, GUILayout.Width(64));
        if (showAll != mShowAll)
        {
            mShowAll = showAll;
            EditorUserSettings.SetConfigValue(SHOW_ALL_KEY, mShowAll ? "1" : "0");
        }

        if (GUILayout.Button("새로고침", EditorStyles.toolbarButton, GUILayout.Width(56)))
            RefreshScenes();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawRow(SceneEntry entry, string activePath)
    {
        bool isActive = entry.Path == activePath;
        bool canOpen = !EditorApplication.isPlayingOrWillChangePlaymode;

        EditorGUILayout.BeginHorizontal();

        bool isFavorite = mFavorites.Contains(entry.Guid);
        if (GUILayout.Button(isFavorite ? "★" : "☆", EditorStyles.miniButton, GUILayout.Width(24)))
            ToggleFavorite(entry.Guid);

        using (new EditorGUI.DisabledScope(!canOpen))
        {
            string label = isActive ? $"● {entry.Name}" : entry.Name;
            var content = new GUIContent(label, $"{entry.Path}\n클릭: 열기");
            if (GUILayout.Button(content, isActive ? mActiveStyle : EditorStyles.miniButtonLeft))
                OpenScene(entry, OpenSceneMode.Single);

            if (GUILayout.Button(new GUIContent("+", "추가로 열기 (Additive)"), EditorStyles.miniButtonMid, GUILayout.Width(22)))
                OpenScene(entry, OpenSceneMode.Additive);

            if (GUILayout.Button(new GUIContent("▶", "이 씬을 열고 Play"), EditorStyles.miniButtonMid, GUILayout.Width(22)))
                PlayScene(entry);
        }

        if (GUILayout.Button(new GUIContent("⌕", "Project 창에서 위치 표시"), EditorStyles.miniButtonRight, GUILayout.Width(22)))
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(entry.Path);
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
        }

        EditorGUILayout.EndHorizontal();
    }

    private bool IsVisible(SceneEntry entry)
    {
        if (!mShowAll && HIDDEN_FOLDERS.Any(f => entry.Path.StartsWith(f)) && !mFavorites.Contains(entry.Guid))
            return false;

        if (!string.IsNullOrEmpty(mSearch) && entry.Name.IndexOf(mSearch, System.StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        return true;
    }

    private void RefreshScenes()
    {
        mScenes.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:SceneAsset", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
                continue;

            mScenes.Add(new SceneEntry
            {
                Guid = guid,
                Path = path,
                Name = Path.GetFileNameWithoutExtension(path),
                Folder = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? string.Empty,
            });
        }

        mScenes.Sort((a, b) =>
        {
            int folder = string.CompareOrdinal(a.Folder, b.Folder);
            return folder != 0 ? folder : string.CompareOrdinal(a.Name, b.Name);
        });
    }

    private static bool OpenScene(SceneEntry entry, OpenSceneMode mode)
    {
        if (mode == OpenSceneMode.Additive)
        {
            Scene loaded = UnitySceneManager.GetSceneByPath(entry.Path);
            if (loaded.IsValid() && loaded.isLoaded)
                return true;
        }
        else if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return false; // 저장 확인 창에서 취소
        }

        EditorSceneManager.OpenScene(entry.Path, mode);
        return true;
    }

    private static void PlayScene(SceneEntry entry)
    {
        if (UnitySceneManager.GetActiveScene().path != entry.Path && !OpenScene(entry, OpenSceneMode.Single))
            return;

        EditorApplication.EnterPlaymode();
    }

    private void ToggleFavorite(string guid)
    {
        if (!mFavorites.Remove(guid))
            mFavorites.Add(guid);

        EditorUserSettings.SetConfigValue(FAVORITE_KEY, string.Join(";", mFavorites));
    }

    private void LoadFavorites()
    {
        mFavorites.Clear();
        string saved = EditorUserSettings.GetConfigValue(FAVORITE_KEY);
        if (string.IsNullOrEmpty(saved))
            return;

        foreach (string guid in saved.Split(';'))
        {
            if (!string.IsNullOrEmpty(guid))
                mFavorites.Add(guid);
        }
    }
}
#endif
