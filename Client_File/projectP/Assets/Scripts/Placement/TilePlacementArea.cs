using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

// 가구가 붙을 수 있는 면. 벽 셀 = 이 층의 PlacementWallTilemap에 타일이 있는 배치 셀, 나머지 배치 셀 = 바닥.
public enum ePlacementSurface
{
    Floor,
    Wall,
}

public class TilePlacementArea : MonoBehaviour
{
    // 배치 가능 칸 강조 오버레이. 바닥 타일(-3)/카펫(-2)/벽 배경(-1) 위, 가구·캐릭터(1) 아래에 그린다.
    private const int HIGHLIGHT_SORTING_ORDER = 0;
    // 칸 테두리 + 옅은 채움 텍스처(32px = 1칸). 잔디처럼 밝은 바닥에서도 보이도록 채움은 흰색, 테두리는 진하게.
    private const int HIGHLIGHT_TEXTURE_SIZE = 32;
    private static readonly Color HIGHLIGHT_FILL = new Color(1f, 1f, 1f, 0.22f);
    private static readonly Color HIGHLIGHT_BORDER = new Color(1f, 1f, 0.75f, 0.85f);
    // 같은 면(바닥/벽)인데 놓을 수 없는 칸(다른 가구가 차지, 손님 접근 칸, 테이블 앞 칸이 막힘 등)은 붉게 표시한다.
    private static readonly Color HIGHLIGHT_BLOCKED_FILL = new Color(1f, 0.25f, 0.25f, 0.28f);
    private static readonly Color HIGHLIGHT_BLOCKED_BORDER = new Color(1f, 0.35f, 0.35f, 0.85f);
    // 들고 있는 가구가 덮는 칸. 놓을 수 있는 동안 초록색이다(막히면 위의 붉은색).
    private static readonly Color HIGHLIGHT_PLACE_FILL = new Color(0.5f, 0.85f, 0.2f, 0.5f);
    private static readonly Color HIGHLIGHT_PLACE_BORDER = new Color(0.7f, 1f, 0.4f, 0.95f);
    // G키 그리드 오버레이: 배치 칸마다 옅은 테두리만 그린다(채움 없음).
    private static readonly Color GRID_OVERLAY_BORDER = new Color(1f, 1f, 1f, 0.28f);
    // 바닥타일 사각형 채우기(Shift+드래그) 범위 미리보기.
    private static readonly Color HIGHLIGHT_FILL_PREVIEW_FILL = new Color(0.35f, 0.85f, 1f, 0.35f);
    private static readonly Color HIGHLIGHT_FILL_PREVIEW_BORDER = new Color(0.45f, 0.9f, 1f, 0.9f);
    // 자유 배치(가구 테스트 툴)에서 유저는 놓을 수 없고 데코로만 놓을 수 있는 칸.
    private static readonly Color HIGHLIGHT_DECO_FILL = new Color(0.7f, 0.4f, 1f, 0.25f);
    private static readonly Color HIGHLIGHT_DECO_BORDER = new Color(0.78f, 0.5f, 1f, 0.85f);
    // 자유 배치 강조를 배치 칸 바깥(잔디 등)으로 넓힐 칸 수.
    private const int FREE_PLACEMENT_HIGHLIGHT_MARGIN = 3;
    // 이 레이어 이상(일반 가구)만 손님 접근 칸을 막는다. 바닥타일(0)/카펫(1)은 위에 서도 되므로 깔 수 있다.
    private const int ACCESS_BLOCKING_LAYER = PlaceableObject.LAYER_FURNITURE_MIN;

    [SerializeField] private Tilemap mTilemap;
    // 벽 가구를 놓을 수 있는 셀을 칠해 둔 보이지 않는 타일맵(PlaceableObjects/PlacementWallTilemap). 비어 있으면 모든 셀을 바닥으로 취급한다.
    [SerializeField] private Tilemap mWallTilemap;

    // 이 영역이 속한 층(WaypointGroup). 처음 필요할 때 찾는다.
    private WaypointGroup mGroup;

    // 디자이너 자유 배치: 칸 규칙(배치 칸 여부·벽/바닥 면·손님 칸)을 무시하고 같은 레이어 겹침만 막는다.
    // 유저가 놓을 수 없는 칸(잔디·벽 끝 등)에 보여 주기용 데코를 놓기 위한 것으로, 가구 테스트 툴 영역과
    // 층 기본 배치를 까는 동안(PlacementModel.ApplyFloorPreset)에만 켠다. 유저 배치에는 쓰지 않는다.
    public bool IsFreePlacement { get; set; }

    private struct BaseSlot
    {
        public int PlacementId;
        public int GroupId;
    }

    // 셀 하나의 점유 정보. 베이스 가구는 레이아웃 순서(FurnitureRow.LayoutOrder)별로 한 칸씩 따로 점유한다 —
    // 같은 레이어끼리만 겹칠 수 없고, 다른 레이어(바닥타일 위 카펫, 카펫 위 테이블 등)는 같은 칸에 겹쳐 놓을 수 있다.
    private class CellOccupant
    {
        public readonly Dictionary<int, BaseSlot> Bases = new Dictionary<int, BaseSlot>();
        public int SubPlacementId = -1;
    }

    // 셀 좌표 -> 점유 정보.
    private readonly Dictionary<Vector3Int, CellOccupant> mOccupants = new Dictionary<Vector3Int, CellOccupant>();
    // placementId -> 그 placement가 차지한 셀 목록. ReleaseByPlacementId에서 역조회용.
    private readonly Dictionary<int, List<Vector3Int>> mCellsByPlacementId = new Dictionary<int, List<Vector3Int>>();
    // 비워둬야 하는 칸(손님 접근 칸 + 작업자가 지정한 비워둘 칸) -> 그 칸을 예약한 placementId들. 일반 가구는 이 칸에 놓을 수 없다.
    // 두 테이블이 같은 칸을 함께 비워두게 할 수 있어 칸 하나에 여러 placement가 걸릴 수 있다.
    private readonly Dictionary<Vector3Int, List<int>> mAccessReservedBy = new Dictionary<Vector3Int, List<int>>();
    // placementId -> 그 placement가 예약한 칸 목록. ReleaseByPlacementId에서 역조회용.
    private readonly Dictionary<int, List<Vector3Int>> mAccessCellsByPlacementId = new Dictionary<int, List<Vector3Int>>();

    // 씬에 켜져 있는 배치 영역들. 철거 모드에서 커서 아래 바닥 칸이 어느 층인지 찾는 데 쓴다(FindContaining).
    private static readonly List<TilePlacementArea> mActiveAreas = new List<TilePlacementArea>();

    // 칠해진 바닥타일을 그리는 런타임 전용 타일맵(RuleTile이 주변 칸에 맞춰 그림을 고른다). 처음 칠할 때 만든다.
    // 무엇이 칠해졌는지는 PlacementModel이 기록하고(세이브), 이 타일맵은 그리기만 한다.
    private Tilemap mFloorTileTilemap;
    // 철거 모드에서 붉게 표시 중인 바닥 칸.
    private Vector3Int? mDemolishCell;

    private Tilemap mHighlightTilemap;
    private Tile mHighlightTile;
    private Tile mBlockedTile;
    private Tile mPlaceTile;
    private Tile mFillPreviewTile;
    private Tile mDecoTile;
    // G키 그리드 오버레이 전용 런타임 타일맵. 처음 켤 때 배치 칸 전체를 한 번 칠해 두고 이후엔 켜고 끄기만 한다.
    private Tilemap mGridOverlayTilemap;
    // 드래그 중인 가구 자신의 칸/손님 접근 칸을 붉게 덮어 칠한 칸 -> 덮기 전 강조 타일(되돌리기용).
    private readonly Dictionary<Vector3Int, TileBase> mPreviewOverwritten = new Dictionary<Vector3Int, TileBase>();

    // 신규 구매 가구를 처음 스폰할 때 이 영역 중앙 근처에 놓기 위한 용도(드래그 시작 전 임시 위치).
    public Bounds Bounds
    {
        get
        {
            if (mTilemap == null)
                return default;

            BoundsInt cellBounds = mTilemap.cellBounds;
            Vector3 min = mTilemap.CellToWorld(cellBounds.min);
            Vector3 max = mTilemap.CellToWorld(cellBounds.max);

            Bounds bounds = new Bounds();
            bounds.SetMinMax(min, max);
            return bounds;
        }
    }

    // 이 영역이 속한 층 ID(부모 WaypointGroup.Order = Floor.csv Tid). 세이브에 가구의 층을 기록하는 데 쓴다.
    public int Floor
    {
        get
        {
            var group = Group;
            return group != null ? group.Order : 0;
        }
    }

    // 테라스층 영역인지(부모 WaypointGroup.IsTerraceZone). 테라스는 쉬는 공간이라 매장 전용 가구(빵 테이블 등)를 놓을 수 없다.
    public bool IsTerrace
    {
        get
        {
            var group = Group;
            return group != null && group.IsTerraceZone;
        }
    }

    private WaypointGroup Group
    {
        get
        {
            if (mGroup == null)
                mGroup = GetComponentInParent<WaypointGroup>();
            return mGroup;
        }
    }

    private void OnEnable()
    {
        mActiveAreas.Add(this);
    }

    private void OnDisable()
    {
        mActiveAreas.Remove(this);
    }

    public bool Contains(Vector3 worldPos)
    {
        return mTilemap != null && mTilemap.HasTile(mTilemap.WorldToCell(worldPos));
    }

    // worldPos가 배치 칸 안에 있는 영역(층). 없으면 null.
    public static TilePlacementArea FindContaining(Vector3 worldPos)
    {
        foreach (var area in mActiveAreas)
        {
            if (area != null && area.Contains(worldPos))
                return area;
        }
        return null;
    }

    public Vector3Int WorldToCell(Vector3 worldPos) => mTilemap.WorldToCell(worldPos);

    #region Walking

    // 걸을 수 있는 칸(배치 칸 중 바닥). 방 모양은 실행 중에 바뀌지 않으므로 처음 한 번만 모은다.
    private HashSet<Vector3Int> mWalkableCells;

    // 가구가 놓이거나 치워질 때마다 바뀌는 번호. 걷던 손님이 길을 다시 찾을 때를 안다.
    public int LayoutVersion { get; private set; }

    private HashSet<Vector3Int> WalkableCells
    {
        get
        {
            if (mWalkableCells != null)
                return mWalkableCells;

            mWalkableCells = new HashSet<Vector3Int>();
            if (mTilemap == null)
                return mWalkableCells;

            foreach (var cell in mTilemap.cellBounds.allPositionsWithin)
            {
                if (IsFloorPaintable(cell))
                    mWalkableCells.Add(new Vector3Int(cell.x, cell.y, 0));
            }
            return mWalkableCells;
        }
    }

    public bool IsWalkableCell(Vector3Int cell) => WalkableCells.Contains(cell);

    public bool IsWalkable(Vector3 worldPos) => IsWalkableCell(WorldToWalkCell(worldPos));

    // 캐릭터의 z와 상관없이 같은 칸이 나오게 한다.
    public Vector3Int WorldToWalkCell(Vector3 worldPos)
    {
        var cell = mTilemap.WorldToCell(worldPos);
        cell.z = 0;
        return cell;
    }

    // 손님이 돌아가야 하는 일반 가구가 있는 칸인지(바닥타일·카펫은 밟는다).
    public bool HasFurniture(Vector3Int cell)
    {
        if (!mOccupants.TryGetValue(cell, out CellOccupant occupant))
            return false;

        foreach (var pair in occupant.Bases)
        {
            if (pair.Key >= ACCESS_BLOCKING_LAYER)
                return true;
        }
        return false;
    }

    // worldPos의 칸. 걸을 수 없는 칸이면 가장 가까운 걸을 수 있는 칸. 이 층에 바닥이 없으면 false.
    public bool TryGetNearestWalkableCell(Vector3 worldPos, out Vector3Int nearest)
    {
        nearest = default;
        if (mTilemap == null)
            return false;

        nearest = WorldToWalkCell(worldPos);
        if (IsWalkableCell(nearest))
            return true;

        float bestDistance = float.MaxValue;
        foreach (var cell in WalkableCells)
        {
            float distance = ((Vector2)(mTilemap.GetCellCenterWorld(cell) - worldPos)).sqrMagnitude;
            if (distance >= bestDistance)
                continue;
            nearest = cell;
            bestDistance = distance;
        }
        return bestDistance < float.MaxValue;
    }

    #endregion

    #region Floor Tiles

    // 바닥타일을 칠할 수 있는 칸: 배치 칸이고 벽이 아닌 바닥. 다른 가구/카펫과는 겹쳐도 된다(그 아래에 깔린다).
    public bool IsFloorPaintable(Vector3Int cell)
    {
        return mTilemap != null && mTilemap.HasTile(cell) && GetSurface(cell) == ePlacementSurface.Floor;
    }

    public bool HasFloorTile(Vector3Int cell)
    {
        return mFloorTileTilemap != null && mFloorTileTilemap.HasTile(cell);
    }

    // 같은 타일을 여러 칸에 한 번에 칠한다(세이브 복원/사각형 채우기). RuleTile은 주변 칸 그림도 같이 갱신한다.
    public void SetFloorTiles(IReadOnlyList<Vector3Int> cells, TileBase tile)
    {
        if (cells == null || cells.Count == 0 || !EnsureFloorTileTilemap())
            return;

        var positions = new Vector3Int[cells.Count];
        var tiles = new TileBase[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            positions[i] = cells[i];
            tiles[i] = tile;
        }
        mFloorTileTilemap.SetTiles(positions, tiles);
    }

    public void EraseFloorTile(Vector3Int cell)
    {
        if (mFloorTileTilemap != null)
            mFloorTileTilemap.SetTile(cell, null);
    }

    public void ClearFloorTiles()
    {
        if (mFloorTileTilemap != null)
            mFloorTileTilemap.ClearAllTiles();
    }

    // 철거 모드에서 커서 아래 바닥 칸을 붉게 표시한다. null이면 표시를 지운다.
    public void SetDemolishCell(Vector3Int? cell)
    {
        if (mDemolishCell == cell)
            return;

        if (mDemolishCell.HasValue && mHighlightTilemap != null)
            mHighlightTilemap.SetTile(mDemolishCell.Value, null);

        mDemolishCell = cell;

        if (cell.HasValue && EnsureHighlightTilemap())
            mHighlightTilemap.SetTile(cell.Value, mBlockedTile);
    }

    // 강조 타일맵과 같은 방식으로 배치 Grid 아래에 바닥 타일맵을 만든다(씬/프리팹에 저장되지 않음).
    private bool EnsureFloorTileTilemap()
    {
        if (mFloorTileTilemap != null)
            return true;

        if (mTilemap == null || mTilemap.layoutGrid == null)
            return false;

        var go = new GameObject("FloorTileLayer") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(mTilemap.layoutGrid.transform, false);

        mFloorTileTilemap = go.AddComponent<Tilemap>();
        mFloorTileTilemap.tileAnchor = mTilemap.tileAnchor;

        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = PlaceableObject.SORTING_FLOOR_TILE;
        return true;
    }

    #endregion

    // 일반(베이스) 가구용 유효 위치 판정: footprint 전체 셀이 타일이 있고, 가구가 붙는 면(벽/바닥)과 일치하며,
    // 같은 레이어를 다른 베이스가 점유하지 않은(또는 selfPlacementId 자신) 경우만 유효. 벽과 바닥에 걸치면 무효.
    // accessOffsets(footprint 기준 셀 오프셋)가 있으면 그 접근 칸들도 손님이 설 수 있는 바닥이어야 하고,
    // clearanceOffsets(비워둘 칸)는 영역 안이면 다른 일반 가구가 없어야 한다(벽/영역 밖은 통과).
    // canReplace: 같은 레이어의 다른 가구 중 덮어쓸 수 있는 것(벽지 드래그 설치가 다른 벽지를 바꿔 붙일 때). null이면 겹치면 무효.
    public bool TryGetSnappedPositionForBase(Vector3 worldPos, Vector2Int footprintCells, int selfPlacementId, ePlacementSurface surface, int layer,
        IReadOnlyList<Vector2Int> accessOffsets, IReadOnlyList<Vector2Int> clearanceOffsets, out Vector3 snappedPos,
        System.Func<int, bool> canReplace = null)
    {
        snappedPos = worldPos;

        if (mTilemap == null)
            return false;

        Vector3Int origin = GetFootprintOrigin(worldPos, footprintCells);
        if (!IsBasePlacementValid(origin, footprintCells, selfPlacementId, surface, layer, accessOffsets, clearanceOffsets, canReplace, IsFreePlacement))
            return false;

        snappedPos = GetFootprintCenterWorld(origin, footprintCells, worldPos.z);
        return true;
    }

    // 기준 셀 origin에 베이스 가구를 놓을 수 있는지(TryGetSnappedPositionForBase의 셀 버전). 대량 설치가 칸마다 검사할 때 쓴다.
    public bool IsBasePlacementValidAt(Vector3Int origin, Vector2Int footprintCells, ePlacementSurface surface, int layer, System.Func<int, bool> canReplace)
    {
        return mTilemap != null && IsBasePlacementValid(origin, footprintCells, -1, surface, layer, null, null, canReplace, IsFreePlacement);
    }

    // origin의 footprint 칸들에서 layer를 차지한 베이스 가구 placementId(중복 없음).
    public List<int> GetBaseOccupantIds(Vector3Int origin, Vector2Int footprintCells, int layer)
    {
        var result = new List<int>();
        foreach (var cell in IterateFootprintCells(origin, footprintCells))
        {
            if (mOccupants.TryGetValue(cell, out CellOccupant occupant) && occupant.Bases.TryGetValue(layer, out BaseSlot slot) &&
                !result.Contains(slot.PlacementId))
                result.Add(slot.PlacementId);
        }
        return result;
    }

    // sub가구용 유효 위치 판정: footprint 전체 셀에 allowedGroupId(0 초과, 즉 실제로 지정된 그룹)의 베이스가 (어느 레이어든)
    // 있고, sub가 비어있거나(또는 selfPlacementId 자신) 있어야 유효.
    // allowedGroupId<=0(미지정)은 항상 무효 — 그룹이 없는 가구(바닥타일/카펫 등, GroupId==0) 위에 아무 sub나 얹히는 걸 막는다.
    public bool TryGetSnappedPositionForSub(Vector3 worldPos, Vector2Int footprintCells, int allowedGroupId, int selfPlacementId, out Vector3 snappedPos)
    {
        snappedPos = worldPos;

        if (mTilemap == null || allowedGroupId <= 0)
            return false;

        Vector3Int origin = GetFootprintOrigin(worldPos, footprintCells);
        if (!IsSubPlacementValid(origin, footprintCells, allowedGroupId, selfPlacementId))
            return false;

        snappedPos = GetFootprintCenterWorld(origin, footprintCells, worldPos.z);
        return true;
    }

    public void OccupyBase(Vector3 worldPos, Vector2Int footprintCells, int placementId, int groupId, int layer,
        IReadOnlyList<Vector2Int> accessOffsets, IReadOnlyList<Vector2Int> clearanceOffsets)
    {
        ReleaseByPlacementId(placementId);

        Vector3Int origin = GetFootprintOrigin(worldPos, footprintCells);
        var cells = GetOrCreateCellList(placementId);
        LayoutVersion++;

        foreach (var cell in IterateFootprintCells(origin, footprintCells))
        {
            GetOrCreateOccupant(cell).Bases[layer] = new BaseSlot { PlacementId = placementId, GroupId = groupId };
            cells.Add(cell);
        }

        List<Vector3Int> reservedCells = null;
        foreach (var cell in IterateAccessCells(origin, accessOffsets).Concat(IterateAccessCells(origin, clearanceOffsets)))
        {
            reservedCells ??= new List<Vector3Int>();
            // 벽/영역 밖에 걸친 비워둘 칸은 예약하지 않는다 — 벽 칸까지 예약하면 그 벽에 액자·선반을 못 건다.
            if (reservedCells.Contains(cell) || !mTilemap.HasTile(cell) || GetSurface(cell) != ePlacementSurface.Floor)
                continue;

            if (!mAccessReservedBy.TryGetValue(cell, out List<int> owners))
            {
                owners = new List<int>();
                mAccessReservedBy[cell] = owners;
            }
            owners.Add(placementId);
            reservedCells.Add(cell);
        }
        if (reservedCells != null)
            mAccessCellsByPlacementId[placementId] = reservedCells;
    }

    public void OccupySub(Vector3 worldPos, Vector2Int footprintCells, int placementId)
    {
        ReleaseByPlacementId(placementId);

        Vector3Int origin = GetFootprintOrigin(worldPos, footprintCells);
        var cells = GetOrCreateCellList(placementId);

        foreach (var cell in IterateFootprintCells(origin, footprintCells))
        {
            GetOrCreateOccupant(cell).SubPlacementId = placementId;
            cells.Add(cell);
        }
    }

    // placementId가 차지했던 셀들에서 자기 몫만 지운다(베이스면 해당 레이어 슬롯, sub면 SubPlacementId).
    // 베이스인지 sub인지, 어느 레이어인지는 셀에 실제로 기록된 값으로 판단하므로 호출부에서 구분해 넘길 필요 없다.
    public void ReleaseByPlacementId(int placementId)
    {
        if (mAccessCellsByPlacementId.TryGetValue(placementId, out List<Vector3Int> accessCells))
        {
            foreach (var cell in accessCells)
            {
                if (!mAccessReservedBy.TryGetValue(cell, out List<int> owners))
                    continue;

                owners.Remove(placementId);
                if (owners.Count == 0)
                    mAccessReservedBy.Remove(cell);
            }
            mAccessCellsByPlacementId.Remove(placementId);
        }

        if (!mCellsByPlacementId.TryGetValue(placementId, out List<Vector3Int> cells))
            return;

        var removeLayers = new List<int>();
        foreach (var cell in cells)
        {
            if (!mOccupants.TryGetValue(cell, out CellOccupant occupant))
                continue;

            removeLayers.Clear();
            foreach (var pair in occupant.Bases)
            {
                if (pair.Value.PlacementId == placementId)
                    removeLayers.Add(pair.Key);
            }
            foreach (int layer in removeLayers)
                occupant.Bases.Remove(layer);

            if (occupant.SubPlacementId == placementId)
                occupant.SubPlacementId = -1;
        }

        mCellsByPlacementId.Remove(placementId);
        LayoutVersion++;
    }

    // basePlacementId가 차지한 셀 위에 올라가 있는 sub가구들의 placementId(중복 없음). 베이스 철거 시 함께 회수하는 데 쓴다.
    public List<int> GetSubPlacementIdsOnBase(int basePlacementId)
    {
        var result = new List<int>();
        if (!mCellsByPlacementId.TryGetValue(basePlacementId, out List<Vector3Int> cells))
            return result;

        foreach (var cell in cells)
        {
            if (!mOccupants.TryGetValue(cell, out CellOccupant occupant) || occupant.SubPlacementId < 0 || result.Contains(occupant.SubPlacementId))
                continue;

            foreach (var slot in occupant.Bases.Values)
            {
                if (slot.PlacementId == basePlacementId && slot.GroupId > 0)
                {
                    result.Add(occupant.SubPlacementId);
                    break;
                }
            }
        }
        return result;
    }

    // basePlacementId가 차지한 셀 중 sub가 하나라도 올라가 있으면 true. 베이스 재드래그(이동) 차단용.
    // sub는 그룹이 지정된 베이스(GroupId>0) 위에만 올라가므로, 그룹 없는 베이스(바닥타일/카펫)는 sub와 무관하게 옮길 수 있다.
    public bool HasAnySubOccupant(int basePlacementId)
    {
        if (!mCellsByPlacementId.TryGetValue(basePlacementId, out List<Vector3Int> cells))
            return false;

        foreach (var cell in cells)
        {
            if (!mOccupants.TryGetValue(cell, out CellOccupant occupant) || occupant.SubPlacementId < 0)
                continue;

            foreach (var slot in occupant.Bases.Values)
            {
                if (slot.PlacementId == basePlacementId && slot.GroupId > 0)
                    return true;
            }
        }
        return false;
    }

    public void ClearAllOccupants()
    {
        LayoutVersion++;
        mOccupants.Clear();
        mCellsByPlacementId.Clear();
        mAccessReservedBy.Clear();
        mAccessCellsByPlacementId.Clear();
        HideHighlight();
    }

    // 배치 셀이 벽인지 바닥인지. 벽 타일맵이 다른 Grid에 있어도 되도록 월드 좌표로 변환해 조회한다.
    public ePlacementSurface GetSurface(Vector3Int cell)
    {
        if (mWallTilemap == null || mTilemap == null)
            return ePlacementSurface.Floor;

        Vector3Int wallCell = mWallTilemap.WorldToCell(mTilemap.GetCellCenterWorld(cell));
        return mWallTilemap.HasTile(wallCell) ? ePlacementSurface.Wall : ePlacementSurface.Floor;
    }

    #region Highlight

    // 드래그 중 베이스 가구를 실제로 놓을 수 있는 자리(footprint 전체 + 손님 칸 + 비워둘 칸 조건을 배치 판정과 똑같이 검사)가
    // 덮는 칸은 밝게, 같은 면인데 어떤 자리로도 덮이지 않는 칸은 붉게 강조한다. 2×2 카펫처럼 큰 가구도 실제 배치 가능 영역과 일치한다.
    public void ShowBaseHighlight(Vector2Int footprintCells, ePlacementSurface surface, int layer, int selfPlacementId,
        IReadOnlyList<Vector2Int> accessOffsets, IReadOnlyList<Vector2Int> clearanceOffsets, System.Func<int, bool> canReplace = null)
    {
        var coverable = CollectCoverableCells(footprintCells,
            origin => IsBasePlacementValid(origin, footprintCells, selfPlacementId, surface, layer, accessOffsets, clearanceOffsets, canReplace, false));

        if (!IsFreePlacement)
        {
            // 바닥 가구를 들고 있으면 벽 칸도 놓을 수 없는 칸으로 보여 준다. 벽 가구일 때 바닥 전체를 붉게 칠하지는 않는다.
            ShowHighlight(coverable.Contains, cell => surface == ePlacementSurface.Floor || GetSurface(cell) == surface);
            return;
        }

        // 자유 배치(가구 테스트 툴): 유저도 놓을 수 있는 칸은 흰색, 데코로만 놓을 수 있는 칸은 보라색, 겹쳐서 막힌 칸은 붉게.
        var bounds = GetFreePlacementHighlightBounds();
        var decoCoverable = CollectCoverableCells(footprintCells,
            origin => IsBasePlacementValid(origin, footprintCells, selfPlacementId, surface, layer, null, null, canReplace, true), bounds);
        ShowFreePlacementHighlight(bounds, coverable, decoCoverable);
    }

    // 자유 배치 강조 범위: 배치 칸 범위를 FREE_PLACEMENT_HIGHLIGHT_MARGIN칸씩 넓힌 것(z는 그대로).
    private BoundsInt GetFreePlacementHighlightBounds()
    {
        var bounds = mTilemap.cellBounds;
        int margin = FREE_PLACEMENT_HIGHLIGHT_MARGIN;
        return new BoundsInt(bounds.xMin - margin, bounds.yMin - margin, bounds.zMin,
            bounds.size.x + margin * 2, bounds.size.y + margin * 2, bounds.size.z);
    }

    private void ShowFreePlacementHighlight(BoundsInt bounds, HashSet<Vector3Int> userCoverable, HashSet<Vector3Int> decoCoverable)
    {
        if (!EnsureHighlightTilemap())
            return;

        mPreviewOverwritten.Clear();
        mDemolishCell = null;
        mHighlightTilemap.ClearAllTiles();

        foreach (var cell in bounds.allPositionsWithin)
        {
            if (userCoverable.Contains(cell))
                mHighlightTilemap.SetTile(cell, mHighlightTile);
            else if (decoCoverable.Contains(cell))
                mHighlightTilemap.SetTile(cell, mDecoTile);
            else
                mHighlightTilemap.SetTile(cell, mBlockedTile);
        }
    }

    // 드래그 중 sub가구를 놓을 수 있는 자리(허용 그룹 베이스 위 + sub 비어 있음)가 덮는 칸을 강조한다.
    public void ShowSubHighlight(Vector2Int footprintCells, int allowedGroupId, int selfPlacementId)
    {
        if (allowedGroupId <= 0)
        {
            ShowHighlight(_ => false, null);
            return;
        }

        var coverable = CollectCoverableCells(footprintCells, origin => IsSubPlacementValid(origin, footprintCells, allowedGroupId, selfPlacementId));
        ShowHighlight(coverable.Contains, null);
    }

    // 배치 영역의 모든 칸을 기준 셀(좌하단)로 놓아 보고, 놓을 수 있는 자리의 footprint 칸을 모은다.
    // searchBounds를 주면(자유 배치 강조) 배치 칸이 아닌 곳까지 그 범위 전체를 기준 셀로 본다.
    private HashSet<Vector3Int> CollectCoverableCells(Vector2Int footprintCells, System.Func<Vector3Int, bool> isValidOrigin, BoundsInt? searchBounds = null)
    {
        var coverable = new HashSet<Vector3Int>();
        foreach (var origin in (searchBounds ?? mTilemap.cellBounds).allPositionsWithin)
        {
            if ((searchBounds == null && !mTilemap.HasTile(origin)) || !isValidOrigin(origin))
                continue;

            foreach (var cell in IterateFootprintCells(origin, footprintCells))
                coverable.Add(cell);
        }
        return coverable;
    }

    public void HideHighlight()
    {
        mPreviewOverwritten.Clear();
        mDemolishCell = null;
        if (mHighlightTilemap != null)
            mHighlightTilemap.ClearAllTiles();
    }

    // 들고 있는 가구가 쓰게 될 칸(자기 칸 + 손님 접근 칸)을 놓을 수 있으면 초록, 막혔으면 붉게 표시한다. 가구를 따라 매번 갱신.
    // 이전에 덮어 칠한 칸은 원래 강조(흰/붉은/없음)로 되돌린 뒤 새 위치를 칠한다.
    public void ShowPlacementPreview(Vector3Int origin, Vector2Int footprintCells, IReadOnlyList<Vector2Int> accessOffsets, IReadOnlyList<Vector2Int> clearanceOffsets, bool isValid)
    {
        if (mHighlightTilemap == null)
            return;

        ClearPlacementPreview();

        var tile = isValid ? mPlaceTile : mBlockedTile;
        foreach (var cell in IterateFootprintCells(origin, footprintCells))
            PaintPreviewCell(cell, tile);
        foreach (var cell in IterateAccessCells(origin, accessOffsets))
            PaintPreviewCell(cell, tile);
        foreach (var cell in IterateAccessCells(origin, clearanceOffsets))
            PaintPreviewCell(cell, tile);
    }

    public void ClearPlacementPreview()
    {
        if (mHighlightTilemap != null)
        {
            foreach (var pair in mPreviewOverwritten)
                mHighlightTilemap.SetTile(pair.Key, pair.Value);
        }
        mPreviewOverwritten.Clear();
    }

    // 사각형 채우기 범위(각 칸 = footprint 기준 셀)를 칠한다. 들고 있는 조각의 미리보기는 지우고 이 범위만 보여 주므로
    // 매 프레임 PlacementModel.UpdatePreview 다음에 호출한다. 지울 때는 ClearPlacementPreview.
    public void ShowFillPreview(IEnumerable<Vector3Int> origins, Vector2Int footprintCells)
    {
        if (mHighlightTilemap == null)
            return;

        ClearPlacementPreview();
        foreach (var origin in origins)
        {
            foreach (var cell in IterateFootprintCells(origin, footprintCells))
                PaintPreviewCell(cell, mFillPreviewTile);
        }
    }

    private void PaintPreviewCell(Vector3Int cell, TileBase tile)
    {
        if (!mTilemap.HasTile(cell) || mPreviewOverwritten.ContainsKey(cell))
            return;

        mPreviewOverwritten[cell] = mHighlightTilemap.GetTile(cell);
        mHighlightTilemap.SetTile(cell, tile);
    }

    // isAvailable 칸은 밝게, 그렇지 않은데 isBlockedCandidate(같은 면 등)인 칸은 붉게 칠한다. isBlockedCandidate가 null이면 붉은 칸은 없다.
    private void ShowHighlight(System.Func<Vector3Int, bool> isAvailable, System.Func<Vector3Int, bool> isBlockedCandidate)
    {
        if (mTilemap == null || !EnsureHighlightTilemap())
            return;

        // 강조를 처음부터 다시 그리므로 이전 미리보기가 덮어쓴 칸 기록은 무효(회전 직후 옛 강조로 되돌리는 문제 방지).
        mPreviewOverwritten.Clear();
        mDemolishCell = null;
        mHighlightTilemap.ClearAllTiles();

        BoundsInt bounds = mTilemap.cellBounds;
        foreach (var cell in bounds.allPositionsWithin)
        {
            if (!mTilemap.HasTile(cell))
                continue;

            if (isAvailable(cell))
                mHighlightTilemap.SetTile(cell, mHighlightTile);
            else if (isBlockedCandidate != null && isBlockedCandidate(cell))
                mHighlightTilemap.SetTile(cell, mBlockedTile);
        }
    }

    // G키 그리드 오버레이를 켜고 끈다(PlacementGridOverlay가 지금 보고 있는 층 영역만 켠다).
    public void SetGridOverlayVisible(bool isVisible)
    {
        if (!isVisible)
        {
            if (mGridOverlayTilemap != null)
                mGridOverlayTilemap.gameObject.SetActive(false);
            return;
        }

        if (EnsureGridOverlayTilemap())
            mGridOverlayTilemap.gameObject.SetActive(true);
    }

    // 강조 타일맵과 같은 방식으로 런타임 전용 그리드 타일맵을 만들고 배치 칸 전체에 테두리 타일을 깐다.
    private bool EnsureGridOverlayTilemap()
    {
        if (mGridOverlayTilemap != null)
            return true;

        if (mTilemap == null || mTilemap.layoutGrid == null)
            return false;

        var go = new GameObject("PlacementGridOverlay") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(mTilemap.layoutGrid.transform, false);

        mGridOverlayTilemap = go.AddComponent<Tilemap>();
        mGridOverlayTilemap.tileAnchor = mTilemap.tileAnchor;

        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = HIGHLIGHT_SORTING_ORDER;

        var tile = CreateHighlightTile(Color.clear, GRID_OVERLAY_BORDER);
        foreach (var cell in mTilemap.cellBounds.allPositionsWithin)
        {
            if (mTilemap.HasTile(cell))
                mGridOverlayTilemap.SetTile(cell, tile);
        }
        return true;
    }

    // 배치 타일맵과 같은 Grid 아래에 런타임 전용 강조 타일맵을 만든다(씬/프리팹에 저장되지 않음).
    private bool EnsureHighlightTilemap()
    {
        if (mHighlightTilemap != null)
            return true;

        var grid = mTilemap.layoutGrid;
        if (grid == null)
            return false;

        var go = new GameObject("PlacementHighlight") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(grid.transform, false);

        mHighlightTilemap = go.AddComponent<Tilemap>();
        mHighlightTilemap.tileAnchor = mTilemap.tileAnchor;

        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = HIGHLIGHT_SORTING_ORDER;

        mHighlightTile = CreateHighlightTile(HIGHLIGHT_FILL, HIGHLIGHT_BORDER);
        mBlockedTile = CreateHighlightTile(HIGHLIGHT_BLOCKED_FILL, HIGHLIGHT_BLOCKED_BORDER);
        mPlaceTile = CreateHighlightTile(HIGHLIGHT_PLACE_FILL, HIGHLIGHT_PLACE_BORDER);
        mFillPreviewTile = CreateHighlightTile(HIGHLIGHT_FILL_PREVIEW_FILL, HIGHLIGHT_FILL_PREVIEW_BORDER);
        mDecoTile = CreateHighlightTile(HIGHLIGHT_DECO_FILL, HIGHLIGHT_DECO_BORDER);
        return true;
    }

    private static Tile CreateHighlightTile(Color fill, Color border)
    {
        var texture = CreateHighlightTexture(fill, border);
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.hideFlags = HideFlags.DontSave;
        tile.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private static Texture2D CreateHighlightTexture(Color fill, Color border)
    {
        int size = HIGHLIGHT_TEXTURE_SIZE;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };

        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                pixels[y * size + x] = isBorder ? border : fill;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    #endregion

    // 기준 셀 origin에 베이스 가구를 놓을 수 있는지 — 실제 배치(TryGetSnappedPositionForBase)와 강조 표시가 같이 쓰는 단일 판정.
    // isFree: 자유 배치 규칙(겹침만 검사)으로 판정할지. 강조 표시는 유저 규칙과 자유 규칙을 둘 다 계산한다.
    private bool IsBasePlacementValid(Vector3Int origin, Vector2Int footprintCells, int selfPlacementId, ePlacementSurface surface, int layer,
        IReadOnlyList<Vector2Int> accessOffsets, IReadOnlyList<Vector2Int> clearanceOffsets, System.Func<int, bool> canReplace, bool isFree)
    {
        foreach (var cell in IterateFootprintCells(origin, footprintCells))
        {
            if (!IsBaseCellAvailable(cell, surface, layer, selfPlacementId, canReplace, isFree))
                return false;
        }

        // 자유 배치는 손님 칸·비워둘 칸 조건도 보지 않는다(데코가 손님 동선과 무관한 곳에 놓일 수 있게).
        if (isFree)
            return true;

        return AreAccessCellsAvailable(origin, accessOffsets, selfPlacementId) && AreClearanceCellsAvailable(origin, clearanceOffsets, selfPlacementId);
    }

    private bool IsSubPlacementValid(Vector3Int origin, Vector2Int footprintCells, int allowedGroupId, int selfPlacementId)
    {
        foreach (var cell in IterateFootprintCells(origin, footprintCells))
        {
            if (!IsSubCellAvailable(cell, allowedGroupId, selfPlacementId))
                return false;
        }
        return true;
    }

    private bool IsBaseCellAvailable(Vector3Int cell, ePlacementSurface surface, int layer, int selfPlacementId, System.Func<int, bool> canReplace, bool isFree)
    {
        if (!isFree)
        {
            if (!mTilemap.HasTile(cell) || GetSurface(cell) != surface)
                return false;

            // 다른 가구의 손님 접근 칸에는 일반 가구를 놓을 수 없다(바닥타일/카펫은 가능).
            if (layer >= ACCESS_BLOCKING_LAYER && IsReservedByOther(cell, selfPlacementId))
                return false;
        }

        return !mOccupants.TryGetValue(cell, out CellOccupant occupant) ||
               !occupant.Bases.TryGetValue(layer, out BaseSlot slot) ||
               slot.PlacementId == selfPlacementId ||
               (canReplace != null && canReplace(slot.PlacementId));
    }

    // 손님 접근 칸: 배치 영역 안의 바닥이고, 다른 일반 가구(레이어 2 이상)가 차지하지 않은 칸이어야 손님이 설 수 있다.
    private bool IsAccessCellAvailable(Vector3Int cell, int selfPlacementId)
    {
        if (!mTilemap.HasTile(cell) || GetSurface(cell) != ePlacementSurface.Floor)
            return false;

        if (!mOccupants.TryGetValue(cell, out CellOccupant occupant))
            return true;

        foreach (var pair in occupant.Bases)
        {
            if (pair.Key >= ACCESS_BLOCKING_LAYER && pair.Value.PlacementId != selfPlacementId)
                return false;
        }
        return true;
    }

    private bool IsReservedByOther(Vector3Int cell, int selfPlacementId)
    {
        if (!mAccessReservedBy.TryGetValue(cell, out List<int> owners))
            return false;

        foreach (int owner in owners)
        {
            if (owner != selfPlacementId)
                return true;
        }
        return false;
    }

    // 비워둘 칸: 벽이거나 배치 영역 밖이면 상관없고(벽에 붙여 놓기 허용), 영역 안 바닥이면 다른 일반 가구가 없어야 한다.
    private bool IsClearanceCellAvailable(Vector3Int cell, int selfPlacementId)
    {
        if (!mTilemap.HasTile(cell) || GetSurface(cell) != ePlacementSurface.Floor)
            return true;

        return IsAccessCellAvailable(cell, selfPlacementId);
    }

    private bool AreClearanceCellsAvailable(Vector3Int origin, IReadOnlyList<Vector2Int> clearanceOffsets, int selfPlacementId)
    {
        foreach (var cell in IterateAccessCells(origin, clearanceOffsets))
        {
            if (!IsClearanceCellAvailable(cell, selfPlacementId))
                return false;
        }
        return true;
    }

    private bool AreAccessCellsAvailable(Vector3Int origin, IReadOnlyList<Vector2Int> accessOffsets, int selfPlacementId)
    {
        foreach (var cell in IterateAccessCells(origin, accessOffsets))
        {
            if (!IsAccessCellAvailable(cell, selfPlacementId))
                return false;
        }
        return true;
    }

    // footprint 기준 셀(origin)에 접근 칸 오프셋을 더한 셀들. 오프셋이 없으면 아무것도 내놓지 않는다.
    private IEnumerable<Vector3Int> IterateAccessCells(Vector3Int origin, IReadOnlyList<Vector2Int> accessOffsets)
    {
        if (accessOffsets == null)
            yield break;

        foreach (var offset in accessOffsets)
            yield return new Vector3Int(origin.x + offset.x, origin.y + offset.y, origin.z);
    }

    private bool IsSubCellAvailable(Vector3Int cell, int allowedGroupId, int selfPlacementId)
    {
        if (!mOccupants.TryGetValue(cell, out CellOccupant occupant))
            return false;

        if (occupant.SubPlacementId >= 0 && occupant.SubPlacementId != selfPlacementId)
            return false;

        foreach (var slot in occupant.Bases.Values)
        {
            if (slot.GroupId == allowedGroupId)
                return true;
        }
        return false;
    }

    // footprintCells 크기의 사각형을 origin부터 채우는 셀 좌표들을 순서대로 내놓는다.
    // TryGetSnappedPositionForBase/ForSub, OccupyBase/OccupySub이 전부 이 하나의 순회 규칙을 공유한다.
    private IEnumerable<Vector3Int> IterateFootprintCells(Vector3Int origin, Vector2Int footprintCells)
    {
        for (int x = 0; x < footprintCells.x; x++)
        {
            for (int y = 0; y < footprintCells.y; y++)
                yield return new Vector3Int(origin.x + x, origin.y + y, origin.z);
        }
    }

    private CellOccupant GetOrCreateOccupant(Vector3Int cell)
    {
        if (!mOccupants.TryGetValue(cell, out CellOccupant occupant))
        {
            occupant = new CellOccupant();
            mOccupants[cell] = occupant;
        }
        return occupant;
    }

    private List<Vector3Int> GetOrCreateCellList(int placementId)
    {
        if (!mCellsByPlacementId.TryGetValue(placementId, out List<Vector3Int> cells))
        {
            cells = new List<Vector3Int>();
            mCellsByPlacementId[placementId] = cells;
        }
        return cells;
    }

    // footprintCells 크기 가구의 기준 셀(좌하단). worldPos는 가구 중심.
    // 짝수 칸 가구는 스냅된 중심이 칸 경계에 걸려 WorldToCell이 부동소수 오차로 한 칸 밀릴 수 있다 —
    // 그 축은 반 칸 밀어서 경계가 아닌 칸 안쪽에서 셀을 구한다(GetFootprintCenterWorld와 왕복해도 같은 셀이 나오게).
    public Vector3Int GetFootprintOrigin(Vector3 worldPos, Vector2Int footprintCells)
    {
        Vector3 cellSize = mTilemap.layoutGrid.cellSize;
        worldPos.x += footprintCells.x % 2 == 0 ? cellSize.x * 0.5f : 0f;
        worldPos.y += footprintCells.y % 2 == 0 ? cellSize.y * 0.5f : 0f;

        Vector3Int center = mTilemap.WorldToCell(worldPos);
        return new Vector3Int(center.x - footprintCells.x / 2, center.y - footprintCells.y / 2, 0);
    }

    // 기준 셀(origin)에서 footprintCells만큼 차지할 때의 가구 중심 월드 좌표.
    public Vector3 GetFootprintCenterWorld(Vector3Int origin, Vector2Int footprintCells, float z)
    {
        Vector3 min = mTilemap.GetCellCenterWorld(origin);
        Vector3 max = mTilemap.GetCellCenterWorld(new Vector3Int(origin.x + footprintCells.x - 1, origin.y + footprintCells.y - 1, origin.z));
        return new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, z);
    }
}
