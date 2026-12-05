using UniRx;
using UnityEngine;
using TMPro;
using Extension;

// 배치 화면 아래 가로 트레이(프리팹 UI_PlacementTray, UI_Root_Lobby 안). 배치 모드(PlacementModel.IsEditMode)일 때만 보인다.
// 상위 탭(바닥가구/벽가구/바닥 타일/벽 타일) + 하위 카테고리 탭(타일 탭에서는 숨김) + 한 줄 조작 안내 + ◀ 가구 카드 ▶ + [접기/펼치기].
// 오른쪽 '선택 가구' 패널의 [보관함]이 SetStoredOnly로 보관 중인 가구만 보기를 켠다.
// UIRootLobby.Init()에서 Init()을 호출한다(GameInstance 의존 초기화 규칙).
public class UIPlacementTray : MonoBehaviour
{
    private const string TEXT_FOLD = "접기";
    private const string TEXT_UNFOLD = "펼치기";

    [Tooltip("배치 모드일 때만 켜는 트레이 전체")]
    [SerializeField] private GameObject mRoot;
    [Tooltip("접으면 숨기는 몸통(탭·목록). 손잡이는 밖에 둔다.")]
    [SerializeField] private GameObject mBody;
    [SerializeField] private UIButtonEx mBtnFold;
    [SerializeField] private TextMeshProUGUI mTextFold;
    [Tooltip("손잡이 화살표 등 접힘 상태에 따라 뒤집을 그림(선택)")]
    [SerializeField] private RectTransform mFoldArrow;

    [Header("Tabs")]
    [SerializeField] private UIPlacementGroupTabs mGroupTabs;
    [SerializeField] private UIFurnitureCategoryTabs mCategoryTabs;
    [SerializeField] private UIPlacementControlGuide mControlGuide;

    [Header("List")]
    [SerializeField] private UIScrollEx mScrollEx;
    [Tooltip("카드 템플릿(UIFurnitureCard). 스크롤 Content 안에 꺼 둔다.")]
    [SerializeField] private GameObject mCardTemplate;
    [SerializeField] private UIButtonEx mBtnPrev;
    [SerializeField] private UIButtonEx mBtnNext;
    [Tooltip("목록이 비었을 때 문구(선택)")]
    [SerializeField] private TextMeshProUGUI mTextEmpty;

    private readonly ReactiveProperty<bool> mIsStoredOnly = new ReactiveProperty<bool>(false);
    private bool mIsFolded;
    private bool mIsInitialized;

    // 보관 중인 가구만 보기(오른쪽 패널 [보관함] 표시용).
    public IReadOnlyReactiveProperty<bool> IsStoredOnly => mIsStoredOnly;

    public void Init()
    {
        if (mIsInitialized) return;
        mIsInitialized = true;

        mIsStoredOnly.AddTo(this);

        mScrollEx.Init(mCardTemplate);
        mScrollEx.SetOnSelect(OnClickCard);

        mGroupTabs.Init(OnSelectGroup);
        if (mCategoryTabs != null)
            mCategoryTabs.Init(_ => RefreshList(true));
        if (mControlGuide != null)
            mControlGuide.Init();

        mBtnFold.OnSubscribeOnClick(() => SetFolded(!mIsFolded)).AddTo(this);
        if (mBtnPrev != null)
            mBtnPrev.OnSubscribeOnClick(() => mScrollEx.ScrollPageHorizontal(-1)).AddTo(this);
        if (mBtnNext != null)
            mBtnNext.OnSubscribeOnClick(() => mScrollEx.ScrollPageHorizontal(1)).AddTo(this);

        var placement = GameInstance.Model.Placement;
        placement.IsEditMode
            .Subscribe(OnEditModeChanged)
            .AddTo(this);

        // 보관 수·선택(체크)·골드(잠금)가 바뀌면 다시 그린다(스크롤 위치 유지).
        placement.InventoryVersion.AsUnitObservable()
            .Merge(placement.Selected.AsUnitObservable())
            .Merge(GoldChanged())
            .Where(_ => mRoot.activeInHierarchy)
            .Subscribe(_ => RefreshList(false))
            .AddTo(this);

        mIsStoredOnly
            .Skip(1)
            .Subscribe(_ => RefreshList(true))
            .AddTo(this);
    }

    public void SetStoredOnly(bool isStoredOnly)
    {
        mIsStoredOnly.Value = isStoredOnly;
        if (isStoredOnly)
            SetFolded(false);
    }

    private void OnEditModeChanged(bool isEditMode)
    {
        mRoot.SetActive(isEditMode);
        if (!isEditMode)
            return;

        // 켤 때마다 바닥가구 · 전체 · 펼친 상태로 시작한다.
        mIsStoredOnly.Value = false;
        SetFolded(false);
        if (mCategoryTabs != null)
            mCategoryTabs.Select(CTable.eFurnitureCategory.All);
        mGroupTabs.Select(CTable.eFurniturePlaceGroup.FloorFurniture);
    }

    private void OnSelectGroup(CTable.eFurniturePlaceGroup group)
    {
        // 타일 탭은 종류가 적고 하위 분류가 없다.
        bool isTileGroup = group == CTable.eFurniturePlaceGroup.FloorTile || group == CTable.eFurniturePlaceGroup.WallTile;
        if (mCategoryTabs != null)
            mCategoryTabs.gameObject.SetActive(!isTileGroup);
        RefreshList(true);
    }

    private void SetFolded(bool isFolded)
    {
        mIsFolded = isFolded;
        if (mBody != null)
            mBody.SetActive(!isFolded);
        if (mTextFold != null)
            mTextFold.SetTextEx(isFolded ? TEXT_UNFOLD : TEXT_FOLD);
        if (mFoldArrow != null)
            mFoldArrow.localScale = new Vector3(1f, isFolded ? -1f : 1f, 1f);
    }

    private void RefreshList(bool scrollToStart)
    {
        var category = mCategoryTabs != null ? mCategoryTabs.Selected : CTable.eFurnitureCategory.All;
        var dataList = GameInstance.Model.Placement.BuildPlacementCardData(mGroupTabs.Selected, category, mIsStoredOnly.Value);
        mScrollEx.SetData(dataList);
        if (scrollToStart)
            mScrollEx.ScrollToLeft();

        if (mTextEmpty != null)
        {
            mTextEmpty.gameObject.SetActive(dataList.Count == 0);
            mTextEmpty.SetTextEx(mIsStoredOnly.Value ? "보관 중인 가구가 없어요" : "이 분류의 가구가 없어요");
        }
    }

    private void OnClickCard(UIScrollRow row)
    {
        if (row is not UIFurnitureCard card || card.CurrentData == null)
            return;

        if (card.CurrentData.IsLocked)
        {
            GameInstance.Model.Notice.Push(eNoticeType.Business, $"골드가 부족해요 · {card.CurrentData.Name} {card.CurrentData.Price:N0}G");
            return;
        }

        // 보관 중인 가구가 있으면 골드 없이 꺼내 놓고, 없으면 산다.
        GameInstance.Model.Placement.TryPlaceOrPurchase(card.CurrentData);
    }

    private static System.IObservable<Unit> GoldChanged()
    {
        var gold = GameInstance.Model.Item.GetWealth(CTable.eMoneyType.Gold);
        return gold != null ? gold.Count.AsUnitObservable() : Observable.Empty<Unit>();
    }
}
