using System.Collections.Generic;
using UnityEngine;

// 층의 바닥 칸만 밟는 길찾기(A*). 벽·칸막이·방 바깥은 절대 지나지 않는다.
// 가구 칸은 돌아가되, 가구로 꽉 막혀 다른 길이 없으면 지나간다(손님이 갇히지 않게).
public static class FloorPathfinder
{
    private const float DIAGONAL_COST = 1.41421356f;
    // 가구 칸 하나를 밟는 비용(칸). 이만큼 돌아가는 길이 있으면 돌아간다.
    private const float FURNITURE_COST = 30f;
    // 곧게 걸을 때 벽·가구와 띄우는 거리(몸 폭의 절반)와 그 검사 간격.
    private const float BODY_HALF_WIDTH = 0.3f;
    private const float SIGHT_STEP = 0.25f;

    private static readonly Vector3Int[] DIRECTIONS =
    {
        new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0),
        new Vector3Int(1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(-1, -1, 0),
    };

    private static readonly List<Vector3Int> mOpen = new List<Vector3Int>();
    private static readonly HashSet<Vector3Int> mClosed = new HashSet<Vector3Int>();
    private static readonly Dictionary<Vector3Int, float> mCost = new Dictionary<Vector3Int, float>();
    private static readonly Dictionary<Vector3Int, Vector3Int> mCameFrom = new Dictionary<Vector3Int, Vector3Int>();
    private static readonly List<Vector3> mPoints = new List<Vector3>();

    // from에서 to까지 차례로 걸어갈 지점들을 result에 담는다(from은 빼고, 마지막은 to). 길이 없으면 false.
    // from·to가 바닥이 아니면(벽에 붙은 계단실 등) 가장 가까운 바닥 칸을 거쳐 드나든다.
    public static bool FindPath(TilePlacementArea area, Vector3 from, Vector3 to, List<Vector3> result)
    {
        result.Clear();
        to.z = from.z;
        if (!area.TryGetNearestWalkableCell(from, out var start) || !area.TryGetNearestWalkableCell(to, out var goal))
            return false;
        if (!Search(area, start, goal))
            return false;

        mPoints.Clear();
        if (!area.IsWalkable(to))
            mPoints.Add(GetCenter(area, goal, from.z));
        for (var cell = goal; cell != start; cell = mCameFrom[cell])
        {
            if (cell != goal)
                mPoints.Add(GetCenter(area, cell, from.z));
        }
        if (!area.IsWalkable(from))
            mPoints.Add(GetCenter(area, start, from.z));
        mPoints.Add(from);
        mPoints.Reverse();
        mPoints.Add(to);

        Straighten(area, result);
        return true;
    }

    // from에서 to 쪽으로 곧게 가다가 벽을 만나기 직전의 자리. 줄 서는 칸이 벽 속이나 옆방으로 넘어가지 않게 한다.
    public static Vector3 ClampBeforeWall(TilePlacementArea area, Vector3 from, Vector3 to)
    {
        if (!area.IsWalkable(from))
            return to;

        var last = from;
        int count = Mathf.CeilToInt(Vector2.Distance(from, to) / SIGHT_STEP);
        for (int i = 1; i <= count; i++)
        {
            var point = Vector3.Lerp(from, to, (float)i / count);
            if (!area.IsWalkable(point))
                return last;
            last = point;
        }
        return to;
    }

    private static bool Search(TilePlacementArea area, Vector3Int start, Vector3Int goal)
    {
        mOpen.Clear();
        mClosed.Clear();
        mCost.Clear();
        mCameFrom.Clear();
        mOpen.Add(start);
        mCost[start] = 0f;

        while (mOpen.Count > 0)
        {
            var current = PopNearest(goal);
            if (current == goal)
                return true;
            mClosed.Add(current);

            foreach (var direction in DIRECTIONS)
            {
                var next = current + direction;
                if (mClosed.Contains(next) || !area.IsWalkableCell(next))
                    continue;

                bool isDiagonal = direction.x != 0 && direction.y != 0;
                // 대각선은 모서리를 스치지 않도록 양옆 칸이 모두 비어 있을 때만 간다.
                if (isDiagonal && (!IsClear(area, new Vector3Int(next.x, current.y, 0)) || !IsClear(area, new Vector3Int(current.x, next.y, 0))))
                    continue;

                float cost = mCost[current] + (isDiagonal ? DIAGONAL_COST : 1f) + (area.HasFurniture(next) ? FURNITURE_COST : 0f);
                bool isKnown = mCost.TryGetValue(next, out float known);
                if (isKnown && cost >= known)
                    continue;

                mCost[next] = cost;
                mCameFrom[next] = current;
                if (!isKnown)
                    mOpen.Add(next);
            }
        }
        return false;
    }

    private static Vector3Int PopNearest(Vector3Int goal)
    {
        int best = 0;
        float bestScore = float.MaxValue;
        for (int i = 0; i < mOpen.Count; i++)
        {
            float score = mCost[mOpen[i]] + Estimate(mOpen[i], goal);
            if (score >= bestScore)
                continue;
            best = i;
            bestScore = score;
        }

        var cell = mOpen[best];
        mOpen[best] = mOpen[mOpen.Count - 1];
        mOpen.RemoveAt(mOpen.Count - 1);
        return cell;
    }

    private static float Estimate(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return Mathf.Max(dx, dy) + (DIAGONAL_COST - 1f) * Mathf.Min(dx, dy);
    }

    // 칸마다 꺾이지 않도록, 곧게 갈 수 있는 데까지는 중간 지점을 뺀다.
    private static void Straighten(TilePlacementArea area, List<Vector3> result)
    {
        int current = 0;
        while (current < mPoints.Count - 1)
        {
            int next = current + 1;
            while (next + 1 < mPoints.Count && CanWalkStraight(area, mPoints[current], mPoints[next + 1]))
                next++;
            result.Add(mPoints[next]);
            current = next;
        }
    }

    private static bool CanWalkStraight(TilePlacementArea area, Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        var side = new Vector3(-delta.y, delta.x, 0f).normalized * BODY_HALF_WIDTH;
        int count = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / SIGHT_STEP));
        for (int i = 0; i <= count; i++)
        {
            var point = from + delta * ((float)i / count);
            if (!IsClear(area, area.WorldToWalkCell(point)) || !IsClear(area, area.WorldToWalkCell(point + side)) || !IsClear(area, area.WorldToWalkCell(point - side)))
                return false;
        }
        return true;
    }

    private static bool IsClear(TilePlacementArea area, Vector3Int cell) => area.IsWalkableCell(cell) && !area.HasFurniture(cell);

    private static Vector3 GetCenter(TilePlacementArea area, Vector3Int cell, float z) => area.GetFootprintCenterWorld(cell, Vector2Int.one, z);
}
