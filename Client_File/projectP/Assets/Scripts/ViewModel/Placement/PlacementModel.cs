using System.Collections.Generic;
using UniRx;
using UnityEngine;

// 켜고 끄는 가구(조명·벽난로·커튼)의 상태. Auto = 눌러서 바꾸지 않음(가구가 정한 기본 상태를 따른다). 세이브에 숫자로 저장한다.
public enum eFurnitureSwitch
{
    Auto = 0,
    On = 1,
    Off = 2,
}

public class PlacedFurnitureRecord
{
    public int Tid;
    // 배치된 월드 좌표. 로드 시에는 Floor/Cell로 다시 계산하고, Floor==0인 구 세이브만 이 값으로 층/셀을 역산한다.
    public Vector3 Position;
    // 배치된 층(WaypointGroup.Order)과 footprint 기준 셀(좌하단). 0층은 미기록(구 세이브).
    public int Floor;
    public Vector2Int Cell;

    // true면 Tid가 CTable.SubFurnitureRow, false면 CTable.FurnitureRow를 가리킨다.
    public bool IsSub;

    // 가구가 바라보는 방향(바닥타일은 그림 회전 단계). 구 세이브는 Down(0).
    public CTable.eFurnitureDirection Direction;
    // 좌우반전(벽가구, 반전 허용 바닥타일). 구 세이브는 false.
    public bool FlipX;
    // 층 기본 배치(FloorPresetData)의 고정 가구. 옮기기/철거 불가, 보유·배치 수에 안 잡히고 가구 리셋에도 남는다.
    public bool Fixed;
    // 색상 번호(FurnitureVisualData 색상 목록 순서). 색 목록이 없는 가구·구 세이브는 0.
    public int ColorIndex;
    // 켜고 끄는 가구의 상태. 보관함에 넣으면 사라진다.
    public eFurnitureSwitch Switch;

    public PlacedFurnitureRecord Clone() => (PlacedFurnitureRecord)MemberwiseClone();
}

// 배치 화면 '선택 가구' — 들고 있는 가구, 또는 방금 놓거나 옮긴 가구. PlacementId<0 = 아직 놓지 않은(새로 꺼낸) 가구.
public readonly struct SelectedFurniture
{
    public static readonly SelectedFurniture None = new SelectedFurniture(0, false, -1);

    public readonly int Tid;
    public readonly bool IsSub;
    public readonly int PlacementId;
    public readonly int ColorIndex;

    public SelectedFurniture(int tid, bool isSub, int placementId, int colorIndex = 0)
    {
        Tid = tid;
        IsSub = isSub;
        PlacementId = placementId;
        ColorIndex = colorIndex;
    }

    public bool IsValid => Tid > 0;
}

// 배치 화면 [되돌리기] 한 번에 되돌릴 작업 묶음(놓기 1번, 철거 1번, 드래그 칠하기 1번 등).
public class PlacementUndoEntry
{
    // 새로 놓은 배치 id(되돌리면 치운다).
    public readonly List<int> AddedIds = new List<int>();
    // 치운 배치(되돌리면 같은 id·칸에 다시 놓는다). 값은 치우기 직전 기록의 복사본.
    public readonly List<KeyValuePair<int, PlacedFurnitureRecord>> RemovedRecords = new List<KeyValuePair<int, PlacedFurnitureRecord>>();
    // 옮긴 배치(되돌리면 원래 칸·방향으로). 값은 옮기기 직전 기록의 복사본.
    public readonly List<KeyValuePair<int, PlacedFurnitureRecord>> MovedFrom = new List<KeyValuePair<int, PlacedFurnitureRecord>>();
    // 바뀐 바닥 칸의 바뀌기 전 Tid(0 = 비어 있었음). 한 묶음 안에서 처음 바뀐 값만 남긴다.
    public readonly Dictionary<(int floor, Vector2Int cell), int> FloorTilesBefore = new Dictionary<(int floor, Vector2Int cell), int>();

    // 가구는 태블릿 상점에서만 사므로(배치 화면은 보관품만 꺼낸다) 되돌리기에 환불 항목이 없다.
    public bool IsEmpty => AddedIds.Count == 0 && RemovedRecords.Count == 0 && MovedFrom.Count == 0
        && FloorTilesBefore.Count == 0;
}

public partial class PlacementModel : IModelBase
{
    public IReadOnlyReactiveProperty<bool> IsPlacing => mIsPlacing;
    private readonly ReactiveProperty<bool> mIsPlacing = new ReactiveProperty<bool>(false);

    public IReadOnlyReactiveProperty<bool> IsValidPosition => mIsValidPosition;
    private readonly ReactiveProperty<bool> mIsValidPosition = new ReactiveProperty<bool>(false);

    public IReadOnlyReactiveProperty<bool> IsEditMode => mIsEditMode;
    private readonly ReactiveProperty<bool> mIsEditMode = new ReactiveProperty<bool>(false);

    // G키 그리드 오버레이 켜짐 여부(사용자 설정). 실제 표시는 배치 모드일 때만(PlacementGridOverlay).
    public IReadOnlyReactiveProperty<bool> IsGridOverlayOn => mIsGridOverlayOn;
    private readonly ReactiveProperty<bool> mIsGridOverlayOn = new ReactiveProperty<bool>(false);

    // 철거 모드(X/Delete). 배치 모드 안에서만 켜지고, 가구를 들고 있는 동안에는 켜지지 않는다.
    public IReadOnlyReactiveProperty<bool> IsDemolishMode => mIsDemolishMode;
    private readonly ReactiveProperty<bool> mIsDemolishMode = new ReactiveProperty<bool>(false);

    // 지금 들고 있는 가구(없으면 null). 손님 동선 재수집이 옮기는 중인 시설의 웨이포인트를 빼는 데 쓴다.
    public PlaceableObject HoldingPlaceable => mIsPlacing.Value ? mPlaceable : null;

    private Transform mTarget;
    private PlaceableObject mPlaceable;
    private TilePlacementArea mArea;
    private Vector3 mOriginPosition;
    // 재드래그를 취소하면 되돌릴 시작 방향/좌우반전.
    private CTable.eFurnitureDirection mOriginDirection;
    private bool mOriginFlipX;
    private Vector2Int mFootprint = Vector2Int.one;

    // 배치 확정된 가구(Tid+위치) 레지스트리. placementId는 최초 배치 시 발급되고,
    // 이후 같은 가구를 다시 옮겨도 같은 id의 위치(Position/Floor/Cell)만 갱신된다(세이브 시 이 딕셔너리를 그대로 직렬화).
    private readonly Dictionary<int, PlacedFurnitureRecord> mDicPlacedFurniture = new();
    private int mNextPlacementId = 1;

    // 칠해진 바닥타일: 층(WaypointGroup.Order) -> (칸 -> FurnitureRow Tid). 가구 배치 기록과 달리 칸마다 오브젝트가 없고,
    // 그림은 층별 바닥 Tilemap(TilePlacementArea)이 RuleTile로 그린다. 세이브 시 이 딕셔너리를 그대로 직렬화한다.
    private readonly Dictionary<int, Dictionary<Vector2Int, int>> mFloorTiles = new();

    // 보유 가구 수(구매한 총 개수, 배치된 것 포함). 보관 중(미배치) = 보유 − 배치. 키 = (IsSub, Tid, 색상 번호) — 같은 가구도 색별로 따로 센다.
    // 가구는 팔 수 없다 — 리셋/취소해도 보유 수는 그대로이고 보관 중으로 돌아간다.
    private readonly Dictionary<(bool isSub, int tid, int color), int> mOwnedFurniture = new();

    // 층 기본 배치(FloorPresetData)를 이미 깐 층. 첫 실행/해금 때 한 번만 깔도록 세이브에 함께 저장한다.
    private readonly HashSet<int> mAppliedPresetFloors = new();

    // 가구 크기 체계가 바뀐 구 세이브(SaveManager가 배치 기록을 버림)면 true — 로비 진입 시 열린 층에 기본 배치를 다시 깐다(보유 수는 그대로).
    public bool NeedsLayoutRebuild { get; set; }

    // 빵 진열대가 없던 옛 세이브. 1F에 한 대 놓아 준다(GetMissingRequiredFacilities). 놓은 뒤에는 일반 가구라 치울 수 있다.
    public bool NeedsFirstStand { get; set; }

    // 들고 있기(IsPlacing)를 거치지 않고 배치가 바뀌었을 때(철거/리셋) 발행. 손님 동선 재수집(WaypointGroup)용.
    public System.IObservable<Unit> PlacedLayoutChanged => mPlacedLayoutChanged;
    private readonly Subject<Unit> mPlacedLayoutChanged = new Subject<Unit>();

    // 보유/배치 수가 바뀔 때마다 증가(가구 목록 UI 갱신용).
    public IReadOnlyReactiveProperty<int> InventoryVersion => mInventoryVersion;
    private readonly ReactiveProperty<int> mInventoryVersion = new ReactiveProperty<int>(0);

    // (IsSub, Tid) -> 아트 설정(CSV VisualPath로 로드). 로드 실패(null)도 기록해 경고를 한 번만 남긴다.
    private readonly Dictionary<(bool isSub, int tid), FurnitureVisualData> mDicVisual = new();

    // 가구 패널에서 고른 가구.
    public IReadOnlyReactiveProperty<SelectedFurniture> Selected => mSelected;
    private readonly ReactiveProperty<SelectedFurniture> mSelected = new ReactiveProperty<SelectedFurniture>(SelectedFurniture.None);

    // [되돌리기] 기록. 배치 모드를 켜고 끌 때와 배치 초기화 때 비운다.
    public IReadOnlyReactiveProperty<bool> IsUndoAvailable => mIsUndoAvailable;
    private readonly ReactiveProperty<bool> mIsUndoAvailable = new ReactiveProperty<bool>(false);
    private readonly List<PlacementUndoEntry> mUndoStack = new List<PlacementUndoEntry>();
    // 드래그 칠하기·지우기처럼 여러 프레임에 걸친 작업을 한 번에 되돌리도록 모으는 중인 묶음(CloseUndoGroup에서 쌓는다).
    private PlacementUndoEntry mOpenUndoGroup;
    // 들고 있는 가구가 상점에서 [배치 하기]로 온 것인지. 자리를 정하는 순간 이 값만큼 골드를 쓴다.
    private bool mIsBuying;
    public bool IsBuying => mIsPlacing.Value && mIsBuying;
    // 사서 놓을 남은 개수(들고 있는 것 포함). 하나를 놓으면 다음 것을 이어서 든다.
    private int mBuyLeft;

    // 이미 놓인 가구를 집었을 때 집기 전 기록(놓기 확정 시 옮기기 되돌리기 기록으로 쓴다).
    private PlacedFurnitureRecord mHoldingMoveBefore;

    public void Init() { }

    public void Dispose()
    {
        mIsPlacing.Dispose();
        mIsValidPosition.Dispose();
        mIsEditMode.Dispose();
        mIsDemolishMode.Dispose();
        mIsGridOverlayOn.Dispose();
        mPlacedLayoutChanged.Dispose();
        mInventoryVersion.Dispose();
        mSelected.Dispose();
        mIsUndoAvailable.Dispose();
        mUndoStack.Clear();
        mOpenUndoGroup = null;
        mHoldingMoveBefore = null;
        mDicPlacedFurniture.Clear();
        mFloorTiles.Clear();
        mOwnedFurniture.Clear();
        mAppliedPresetFloors.Clear();
        NeedsLayoutRebuild = false;
        NeedsFirstStand = false;
        mDicVisual.Clear();
    }
}
