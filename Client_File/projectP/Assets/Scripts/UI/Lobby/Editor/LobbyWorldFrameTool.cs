using UnityEditor;
using UnityEngine;

// 열린 씬의 층(WaypointGroup)마다 월드 액자(LobbyWorldFrame)를 하나씩 만든다. 이미 있는 층은 건너뛴다.
// 처음 크기 = 그 층 배치 영역(ZoneAreas)을 합친 크기 + 여유. 만든 뒤 층마다 Inspector에서 Size·위치를 직접 맞춘다.
public static class LobbyWorldFrameTool
{
    private const float INITIAL_MARGIN = 1f;

    [MenuItem("Tools/Lobby/층 액자 만들기")]
    private static void CreateFramesForOpenScene()
    {
        var groups = Object.FindObjectsByType<WaypointGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int created = 0;
        int skipped = 0;

        foreach (var group in groups)
        {
            if (group == null || EditorUtility.IsPersistent(group))
                continue;

            if (group.GetComponentInChildren<LobbyWorldFrame>(true) != null)
            {
                skipped++;
                continue;
            }

            var bounds = GetZoneBounds(group, out bool hasBounds);
            var center = hasBounds ? bounds.center : group.transform.position;
            var size = hasBounds ? (Vector2)bounds.size + Vector2.one * (INITIAL_MARGIN * 2f) : new Vector2(20f, 14f);

            var go = new GameObject("WorldFrame");
            Undo.RegisterCreatedObjectUndo(go, "층 액자 만들기");
            go.transform.SetParent(group.transform, false);
            go.transform.position = new Vector3(center.x, center.y, group.transform.position.z);

            // 에디터에서 붙이면 스크립트 기본 참조(액자 스프라이트·Unlit 머티리얼)가 채워진다.
            var frame = Undo.AddComponent<LobbyWorldFrame>(go);
            frame.SetSize(size);
            EditorUtility.SetDirty(frame);
            created++;
        }

        Debug.Log($"[LobbyWorldFrameTool] 층 액자 {created}개 만듦, 이미 있어서 건너뜀 {skipped}개. 층마다 WorldFrame의 Size/위치를 맞춘 뒤 씬을 저장하세요.");
    }

    private static Bounds GetZoneBounds(WaypointGroup group, out bool hasBounds)
    {
        hasBounds = false;
        var result = new Bounds();
        if (group.ZoneAreas == null)
            return result;

        foreach (var area in group.ZoneAreas)
        {
            if (area == null)
                continue;
            var b = area.Bounds;
            if (b.size.x <= 0f || b.size.y <= 0f)
                continue;
            if (!hasBounds)
            {
                result = b;
                hasBounds = true;
            }
            else
            {
                result.Encapsulate(b);
            }
        }
        return result;
    }
}
