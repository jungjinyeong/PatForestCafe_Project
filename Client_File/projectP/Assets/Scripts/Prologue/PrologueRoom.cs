using System.Collections.Generic;
using CTable;
using UnityEngine;

// 프롤로그 동안의 1F. 층 기본 배치(FloorPresetData)의 가구 자리와 걸을 수 있는 칸, 화덕까지 가는 길을 알려 준다.
// 위치는 모두 발 기준 월드 좌표다.
public class PrologueRoom : IProloguePlace
{
    // 발이 차지하는 폭과 높이의 절반(칸). 벽에 몸이 파묻히지 않게 한다.
    private static readonly Vector2 FOOT_HALF_SIZE = new Vector2(0.3f, 0.15f);
    // 처음 서는 자리는 화덕보다 이만큼(칸) 아래 줄이다. 시작 화면에 화덕이 함께 보이게 한다.
    private const float START_BELOW_OVEN = 3f;
    // 계산대 뒤쪽 벽에서 단추를 거는 높이(벽 아래 끝부터).
    private const float BUTTON_HEIGHT = 1.3f;
    // 이 아래 순서는 벽과 바닥에 붙는 그림이 쓴다. 캐릭터와 바닥 가구는 발이 아래에 있을수록 앞에 그린다.
    private const int ORDER_BASE = 20;
    public const int ORDER_WALL = 5;
    public const int ORDER_FLOOR = 10;
    private const float PIXELS_PER_UNIT = 32f;
    // 낙엽은 화덕에서 이만큼(칸)까지만 날아간다. 멀리 밀려난 잎을 찾아다니지 않게 한다.
    private const float LEAF_RANGE = 9f;
    private static readonly Vector3Int[] DIRECTIONS = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };

    private readonly TilePlacementArea mArea;
    private readonly Vector3Int mMinCell;
    private readonly HashSet<Vector3Int> mBlocked = new HashSet<Vector3Int>();
    // 낙엽이 있을 수 있는 칸마다, 화덕 앞 칸까지 가는 다음 칸. 낙엽이 구석에 끼었을 때 이 길로 빼낸다.
    private readonly Dictionary<Vector3Int, Vector3Int> mNextToOven = new Dictionary<Vector3Int, Vector3Int>();

    public TilePlacementArea Area => mArea;
    public FloorPresetData Preset { get; }

    // 1F 전체(벽 포함)의 월드 범위. 카메라가 이 밖으로 나가지 않게 한다.
    public Bounds Bounds { get; }
    public Material ActorMaterial => null;
    public Vector2 StartPosition { get; }
    public Rect OvenRect { get; }
    public Rect CounterRect { get; }
    public Rect PickupRect { get; }
    // 화덕 아궁이 앞. 낙엽이 여기로 들어간다.
    public Vector2 OvenMouth => new Vector2(OvenRect.center.x, OvenRect.yMin - 0.05f);
    // 출입구 문턱과 그 안쪽.
    public Vector2 DoorPosition { get; }
    public Vector2 DoorInside => DoorPosition + Vector2.down * 1.4f;
    // 단추를 거는 벽의 가운데.
    public Vector2 ButtonPosition { get; }

    private PrologueRoom(TilePlacementArea area, FloorPresetData preset)
    {
        mArea = area;
        Preset = preset;
        Bounds = area.Bounds;
        mMinCell = area.WorldToCell(Bounds.min + new Vector3(0.5f, 0.5f, 0f));

        OvenRect = GetRect(Find(preset, eFurnitureType.Oven));
        CounterRect = GetRect(Find(preset, eFurnitureType.Counter));
        PickupRect = GetRect(Find(preset, eFurnitureType.PickupTable));
        var exit = GetRect(Find(preset, eFurnitureType.Exit));
        DoorPosition = new Vector2(exit.center.x, exit.yMin - 0.2f);

        foreach (var entry in preset.Furniture)
        {
            var row = entry.IsSub ? null : GameInstance.Table.Get<FurnitureRow>(entry.Tid);
            if (row != null && PlaceableObject.GetSurface(row) == ePlacementSurface.Floor && row.FurnitureType != eFurnitureType.PickupTable)
                Block(GetRect(entry));
        }

        StartPosition = GetCellCenter(FindNearestWalkable(area.WorldToCell(new Vector3(CounterRect.center.x, OvenRect.center.y - START_BELOW_OVEN))));
        ButtonPosition = new Vector2(CounterRect.center.x, GetWallBottom(CounterRect.center.x) + BUTTON_HEIGHT);
        BuildPathToOven();
    }

    // 그 층의 영역이나 이야기에 쓰는 가구가 기본 배치에 없으면 null.
    public static PrologueRoom Create(int floor)
    {
        var areas = Object.FindObjectsByType<TilePlacementArea>(FindObjectsSortMode.None);
        var area = System.Array.Find(areas, a => a.Floor == floor);
        var preset = GameInstance.Resource.LoadSync<FloorPresetData>(FloorPresetData.GetAddress(floor));
        if (area == null || preset == null)
            return null;

        foreach (var type in new[] { eFurnitureType.Oven, eFurnitureType.Counter, eFurnitureType.PickupTable, eFurnitureType.Exit })
        {
            if (Find(preset, type) == null)
                return null;
        }
        return new PrologueRoom(area, preset);
    }

    // 발이 y에 있는 그림의 그리는 순서.
    public int GetOrder(float y) => ORDER_BASE + Mathf.Max(0, Mathf.RoundToInt((Bounds.max.y - y) * PIXELS_PER_UNIT));

    // 가구가 놓인 자리는 걸을 수 없다.
    public void Block(Rect rect)
    {
        var min = mArea.WorldToCell(rect.min + Vector2.one * 0.5f);
        for (int x = 0; x < Mathf.RoundToInt(rect.width); x++)
        {
            for (int y = 0; y < Mathf.RoundToInt(rect.height); y++)
                mBlocked.Add(new Vector3Int(min.x + x, min.y + y, 0));
        }
    }

    // 발 네 귀퉁이가 모두 바닥이어야 설 수 있다.
    public bool CanStand(Vector2 position)
    {
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                if (!IsWalkable(position + Vector2.Scale(FOOT_HALF_SIZE, new Vector2(x, y))))
                    return false;
            }
        }
        return true;
    }

    public bool IsWalkable(Vector2 position) => IsWalkable(mArea.WorldToWalkCell(position));

    // 낙엽이 있을 수 있는 바닥. 여기서는 어디서든 화덕까지 길이 이어진다.
    public bool IsLeafFloor(Vector2 position) => mNextToOven.ContainsKey(mArea.WorldToWalkCell(position));

    // 가장 가까운 걸을 수 있는 칸의 가운데.
    public Vector2 GetNearestWalkable(Vector2 position) => GetCellCenter(FindNearestWalkable(mArea.WorldToWalkCell(position)));

    // from에서 to까지 네 방향으로만 걷는 길(칸 가운데들). to가 바닥이 아니면 거기서 가장 가까운 바닥까지 간다.
    public List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        var start = mArea.WorldToWalkCell(from);
        var goal = FindNearestWalkable(mArea.WorldToWalkCell(to));
        var cameFrom = new Dictionary<Vector3Int, Vector3Int> { [start] = start };
        Spread(start, cameFrom, goal, null);

        var path = new List<Vector2>();
        if (!cameFrom.ContainsKey(goal))
            return path;

        for (var cell = goal; cell != start; cell = cameFrom[cell])
            path.Add(GetCellCenter(cell));
        path.Reverse();
        return path;
    }

    // 화덕 쪽으로 한 칸 다가간 자리. 화덕 앞 칸이면 아궁이.
    public Vector2 GetNextToOven(Vector2 position)
    {
        var cell = FindNearestWalkable(mArea.WorldToWalkCell(position));
        return mNextToOven.TryGetValue(cell, out var next) && next != cell ? GetCellCenter(next) : OvenMouth;
    }

    // 사각형 가장자리까지의 거리(칸).
    public static float GetDistance(Rect rect, Vector2 position)
    {
        var nearest = new Vector2(Mathf.Clamp(position.x, rect.xMin, rect.xMax), Mathf.Clamp(position.y, rect.yMin, rect.yMax));
        return Vector2.Distance(position, nearest);
    }

    private static FloorPresetData.FurnitureEntry Find(FloorPresetData preset, eFurnitureType type) =>
        preset.Furniture.Find(e => !e.IsSub && GameInstance.Table.Get<FurnitureRow>(e.Tid)?.FurnitureType == type);

    private Rect GetRect(FloorPresetData.FurnitureEntry entry)
    {
        var row = GameInstance.Table.Get<FurnitureRow>(entry.Tid);
        Vector2 corner = GetCellCenter(new Vector3Int(entry.Cell.x, entry.Cell.y, 0)) - Vector2.one * 0.5f;
        return new Rect(corner, new Vector2(Mathf.Max(1, row.Width), Mathf.Max(1, row.Height)));
    }

    private void BuildPathToOven()
    {
        var goal = FindNearestWalkable(mArea.WorldToWalkCell(OvenMouth));
        var range = GetRoomRange(goal);
        mNextToOven[goal] = goal;
        Spread(goal, mNextToOven, null, cell =>
        {
            var center = GetCellCenter(cell);
            return center.x > range.x && center.x < range.y && Vector2.Distance(center, OvenMouth) < LEAF_RANGE;
        });
    }

    // start에서 네 방향으로 퍼져 나가며 각 칸에 바로 앞 칸을 적는다. goal에 닿으면 멈추고, isInside가 있으면 그 안에서만 퍼진다.
    private void Spread(Vector3Int start, Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int? goal, System.Func<Vector3Int, bool> isInside)
    {
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(start);
        while (queue.Count > 0 && !(goal.HasValue && cameFrom.ContainsKey(goal.Value)))
        {
            var cell = queue.Dequeue();
            foreach (var direction in DIRECTIONS)
            {
                var next = cell + direction;
                if (cameFrom.ContainsKey(next) || !IsWalkable(next) || (isInside != null && !isInside(next)))
                    continue;
                cameFrom[next] = cell;
                queue.Enqueue(next);
            }
        }
    }

    // 그 줄에서 양옆 벽까지. 가구는 벽으로 치지 않는다.
    private Vector2 GetRoomRange(Vector3Int cell)
    {
        var left = cell;
        var right = cell;
        while (mArea.IsWalkableCell(left + Vector3Int.left))
            left += Vector3Int.left;
        while (mArea.IsWalkableCell(right + Vector3Int.right))
            right += Vector3Int.right;
        return new Vector2(GetCellCenter(left).x - 0.5f, GetCellCenter(right).x + 0.5f);
    }

    // x 줄에서 가장 위 바닥의 위 끝.
    private float GetWallBottom(float x)
    {
        var cell = mArea.WorldToWalkCell(new Vector3(x, CounterRect.yMax + 0.5f));
        while (IsWalkable(cell))
            cell += Vector3Int.up;
        return GetCellCenter(cell).y - 0.5f;
    }

    private bool IsWalkable(Vector3Int cell) => mArea.IsWalkableCell(cell) && !mBlocked.Contains(cell);

    private Vector2 GetCellCenter(Vector3Int cell) =>
        (Vector2)Bounds.min + new Vector2(cell.x - mMinCell.x + 0.5f, cell.y - mMinCell.y + 0.5f);

    private Vector3Int FindNearestWalkable(Vector3Int target)
    {
        target.z = 0;
        if (IsWalkable(target))
            return target;

        var best = target;
        int bestDistance = int.MaxValue;
        var max = mArea.WorldToCell(Bounds.max);
        for (int x = mMinCell.x; x <= max.x; x++)
        {
            for (int y = mMinCell.y; y <= max.y; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                int distance = (cell - target).sqrMagnitude;
                if (distance >= bestDistance || !IsWalkable(cell))
                    continue;
                best = cell;
                bestDistance = distance;
            }
        }
        return best;
    }
}
