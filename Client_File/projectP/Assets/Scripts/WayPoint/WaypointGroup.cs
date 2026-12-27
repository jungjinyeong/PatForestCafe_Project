using System.Collections.Generic;
using Sirenix.OdinInspector;
using UniRx;
using UnityEngine;

public class WaypointGroup : MonoBehaviour
{
    // 층 ID = Floor.csv Tid(1 조리실, 2 B2, 3 B1, 4 1F, 5~7 T1~T3). 해금·세이브·카메라 층 이동이 이 값으로 층을 찾는다.
    [SerializeField] private int mOrder;
    [Header("Static Waypoints (SpwanPoint / Exit)")]
    [SerializeField] private Waypoint[] mStaticWaypoints;

    [Header("Zone Areas (가구 배치 영역, 이 존에 속한 Trigger 웨이포인트를 스캔할 범위)")]
    [SerializeField] private TilePlacementArea[] mZoneAreas;

    [Header("Option")]
    // 테라스층(T1~T3)이면 체크. 손님은 매장층 방문 후 열린 테라스 중 무작위 한 곳으로 간다.
    [SerializeField] private bool mIsTerraceZone = false;

    private readonly List<Waypoint> mDynamicTriggerWaypoints = new List<Waypoint>();
    // 배치 가구(출입구·통합계단실)에 붙은 SpwanPoint/Exit 웨이포인트. 고정 배열(mStaticWaypoints)과 함께 쓴다.
    private readonly List<Waypoint> mDynamicStaticWaypoints = new List<Waypoint>();
    private CompositeDisposable mDisposables;

    public int Order => mOrder;
    public Waypoint[] StaticWaypoints => mStaticWaypoints;
    public TilePlacementArea[] ZoneAreas => mZoneAreas;

    public bool IsTerraceZone => mIsTerraceZone;

    public void Init()
    {
        RescanDynamicWaypoints();

        mDisposables?.Dispose();
        mDisposables = new CompositeDisposable();

        GameInstance.Model.Placement.IsPlacing
            .Where(isPlacing => !isPlacing)
            .Subscribe(_ => RescanDynamicWaypoints())
            .AddTo(mDisposables);

        // 철거/대량 설치/리셋처럼 들고 있기(IsPlacing)를 거치지 않고 배치가 바뀌는 경우에도 손님 목표 후보를 다시 모은다.
        // 철거된 가구는 파괴 전에 비활성화되므로 같은 프레임의 재스캔(FindObjectsByType)에 걸리지 않는다.
        GameInstance.Model.Placement.PlacedLayoutChanged
            .Subscribe(_ => RescanDynamicWaypoints())
            .AddTo(mDisposables);
    }

    // 배치 영역 안의 가구 웨이포인트를 다시 모은다. Trigger(진열대·계산대·키오스크 등)와
    // SpwanPoint/Exit(출입구·통합계단실 가구)를 따로 담는다. 고정 배열에 이미 있는 웨이포인트는 빼서 두 번 세지 않는다.
    public void RescanDynamicWaypoints()
    {
        mDynamicTriggerWaypoints.Clear();
        mDynamicStaticWaypoints.Clear();

        if (mZoneAreas == null || mZoneAreas.Length == 0)
            return;

        // 들고 옮기는 중인 가구(출입구·계단실·계산대 등)의 웨이포인트는 커서를 따라다니므로 놓을 때까지 뺀다.
        var held = GameInstance.Model.Placement.HoldingPlaceable;

        foreach (var wp in FindObjectsByType<Waypoint>(FindObjectsSortMode.None))
        {
            if (wp == null || !IsInsideAnyZoneArea(wp.transform.position))
                continue;
            if (held != null && wp.transform.IsChildOf(held.transform))
                continue;

            var category = wp.GetCategoryType();
            if (category == Waypoint.eWaypointCategoryType.Trigger)
                mDynamicTriggerWaypoints.Add(wp);
            else if ((category == Waypoint.eWaypointCategoryType.SpwanPoint || category == Waypoint.eWaypointCategoryType.Exit) && !IsStaticWaypoint(wp))
                mDynamicStaticWaypoints.Add(wp);
        }
    }

    public Waypoint GetSpawnPoint()
    {
        foreach (var wp in EnumerateStaticAndPlaced())
        {
            if (wp.GetCategoryType() == Waypoint.eWaypointCategoryType.SpwanPoint)
                return wp;
        }
        return null;
    }

    public Waypoint[] GetSpawnPoints()
    {
        var spawnPoints = new List<Waypoint>();
        foreach (var wp in EnumerateStaticAndPlaced())
        {
            if (wp.GetCategoryType() == Waypoint.eWaypointCategoryType.SpwanPoint)
                spawnPoints.Add(wp);
        }
        return spawnPoints.ToArray();
    }

    // 층 이동 지점: 이 층의 통합계단실(Exit_Stairwell) 웨이포인트. 계단실 가구는 옮길 수 있어 캐시하지 않고 재스캔 목록에서 찾는다.
    // 계단실이 없는 층은 SpawnPoint로 대신한다.
    public Waypoint GetStairwellPoint()
    {
        foreach (var wp in EnumerateStaticAndPlaced())
        {
            if (wp.WaypointType == Waypoint.eWaypointType.Exit_Stairwell)
                return wp;
        }
        return GetSpawnPoint();
    }

    // 고정 배열 + 배치 가구의 SpwanPoint/Exit 웨이포인트(파괴된 것 제외).
    private IEnumerable<Waypoint> EnumerateStaticAndPlaced()
    {
        if (mStaticWaypoints != null)
        {
            foreach (var wp in mStaticWaypoints)
            {
                if (wp != null)
                    yield return wp;
            }
        }

        foreach (var wp in mDynamicStaticWaypoints)
        {
            if (wp != null)
                yield return wp;
        }
    }

    private bool IsStaticWaypoint(Waypoint wp)
    {
        return mStaticWaypoints != null && System.Array.IndexOf(mStaticWaypoints, wp) >= 0;
    }

    // 이 층에 놓인 특정 타입의 Trigger 웨이포인트(가구 철거로 파괴된 것 제외)를 result에 더한다. 예: 테라스 좌석.
    public void CollectTriggerWaypoints(Waypoint.eWaypointType type, List<Waypoint> result)
    {
        foreach (var wp in mDynamicTriggerWaypoints)
        {
            if (wp != null && wp.WaypointType == type)
                result.Add(wp);
        }
    }

    // 자유 배회용 목표 탐색: SpwanPoint/Exit는 씬 고정(mStaticWaypoints) + 출입구·계단실 가구에서,
    // Trigger(가구/주문받는 NPC에 배치된 웨이포인트)는 런타임 동적 스캔 풀(mDynamicTriggerWaypoints)에서 찾는다.
    public bool TryGetRandomWaypoint(Waypoint.eWaypointCategoryType category, Waypoint.eWaypointType? specificType, out Waypoint result)
    {
        return TryGetRandomWaypoint(category, specificType, null, out result);
    }

    // filter: 후보 조건(예: 재고가 있는 진열대만, 방금 들른 진열대 제외). null이면 조건 없음.
    public bool TryGetRandomWaypoint(Waypoint.eWaypointCategoryType category, Waypoint.eWaypointType? specificType, System.Func<Waypoint, bool> filter, out Waypoint result)
    {
        result = null;

        var pool = category == Waypoint.eWaypointCategoryType.Trigger ? mDynamicTriggerWaypoints : EnumerateStaticAndPlaced();

        var candidates = new List<Waypoint>();
        foreach (var wp in pool)
        {
            if (wp == null || wp.GetCategoryType() != category)
                continue;

            if (specificType.HasValue && wp.WaypointType != specificType.Value)
                continue;

            if (filter != null && !filter(wp))
                continue;

            candidates.Add(wp);
        }

        if (candidates.Count == 0)
            return false;

        result = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    private bool IsInsideAnyZoneArea(Vector3 worldPos)
    {
        foreach (var area in mZoneAreas)
        {
            if (area != null && area.Contains(worldPos))
                return true;
        }
        return false;
    }

#if UNITY_EDITOR
    // Trigger 웨이포인트는 가구/주문받는 NPC 프리팹으로 이동했으므로, 이 버튼은 남은 고정 웨이포인트(SpwanPoint/Exit)만 수집한다.
    [Button("FindWaypoint")]
    private void FindWaypoint()
    {
        var found = new List<Waypoint>();
        foreach (var wp in GetComponentsInChildren<Waypoint>())
        {
            if (wp != null && wp.GetCategoryType() != Waypoint.eWaypointCategoryType.Trigger)
                found.Add(wp);
        }
        mStaticWaypoints = found.ToArray();
    }
#endif
}
