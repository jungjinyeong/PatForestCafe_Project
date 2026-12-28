using System.Collections.Generic;
using UnityEngine;

// 벽을 지나지 않고 걷기. 목표까지 바닥 칸을 따라가는 길(FloorPathfinder)을 구해 그 길대로 걷는다.
public partial class CharNpc
{
    // 목표가 이만큼 움직이면(영업 중 가구 옮기기) 길을 다시 찾는다.
    private const float REPATH_DISTANCE = 0.01f;

    private readonly List<Vector3> mFloorPath = new List<Vector3>();
    private int mFloorPathIndex;
    private bool mHasFloorPath;
    private Vector3 mFloorPathTarget;
    private int mFloorPathVersion;

    // 한 프레임만큼 target 쪽으로 걷는다. 배치 영역이 없는 곳(테스트 씬 등)이면 예전처럼 곧장 걷는다.
    private void WalkTowards(Vector3 target)
    {
        target.z = transform.position.z;
        var area = GetWalkArea();
        if (area == null || !UpdateFloorPath(area, target))
        {
            StepTowards((target - transform.position).normalized);
            return;
        }

        var before = transform.position;
        var position = before;
        float left = mMoveSpeed * GameInstance.Time.WorldDelta;
        while (left > 0f && mFloorPathIndex < mFloorPath.Count)
        {
            var point = mFloorPath[mFloorPathIndex];
            float distance = Vector3.Distance(position, point);
            position = Vector3.MoveTowards(position, point, left);
            left -= distance;
            if (left >= 0f)
                mFloorPathIndex++;
        }
        transform.position = position;

        float moveX = position.x - before.x;
        if (mSpriteRenderer != null && Mathf.Abs(moveX) > 0.0001f)
            mSpriteRenderer.flipX = moveX < 0f;
    }

    // 목표나 가구 배치가 바뀌었을 때만 길을 다시 찾는다.
    private bool UpdateFloorPath(TilePlacementArea area, Vector3 target)
    {
        bool isSame = mHasFloorPath && mFloorPathVersion == area.LayoutVersion
            && (mFloorPathTarget - target).sqrMagnitude <= REPATH_DISTANCE * REPATH_DISTANCE;
        if (isSame && mFloorPathIndex < mFloorPath.Count)
            return true;

        mHasFloorPath = FloorPathfinder.FindPath(area, transform.position, target, mFloorPath);
        mFloorPathIndex = 0;
        mFloorPathTarget = target;
        mFloorPathVersion = area.LayoutVersion;
        return mHasFloorPath;
    }

    private void ClearFloorPath() => mHasFloorPath = false;

    // 시설 앞에서 줄 서는 자리가 벽 너머면 벽 앞까지만 간다.
    private Vector3 KeepInRoom(Vector3 anchor, Vector3 point)
    {
        var area = GetWalkArea();
        return area != null ? FloorPathfinder.ClampBeforeWall(area, anchor, point) : point;
    }

    private TilePlacementArea GetWalkArea()
    {
        if (mCurrentGroup != null && mCurrentGroup.ZoneAreas != null)
        {
            foreach (var area in mCurrentGroup.ZoneAreas)
            {
                if (area != null)
                    return area;
            }
        }
        return TilePlacementArea.FindContaining(transform.position);
    }
}
