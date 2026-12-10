using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 상점가 똘이 [가구 구입] — 왼쪽 카테고리 탭 + 가구 카드 그리드, 오른쪽 상세(미리보기·색 선택·설명·크기·사용 장소·보유·수량·합계·[구매하기]).
// 가구는 여기서만 산다: [구매하기]는 고른 색을 수량만큼 사서 보관함에 넣기만 하고(PlacementModel.TryPurchaseToStorage),
// 배치는 로비 [가구 배치] 화면에서 보관품을 꺼내 놓는다. 영업 중에도 살 수 있다.
// [←](UIWndBase mBtnClose)는 이 창만 닫아 상점가로 돌아가고, [X]는 상점가까지 같이 닫는다.
// 그리드는 UIScrollEx가 GridLayoutGroup을 지원하지 않아 카드 템플릿을 직접 복제·재사용한다.
public class UIPopupShopFurniture : UIWndBase, IUIParam<UIPopupShopFurniture.Param>
{
    public struct Param
    {
    }

    private const int MAX_QUANTITY = 99;
    private static readonly Color TOTAL_NORMAL_COLOR = new Color(0.329f, 0.208f, 0.133f, 1f);
    private static readonly Color TOTAL_SHORT_COLOR = new Color(0.78f, 0.22f, 0.18f, 1f);

    [Header("Header")]
    [Tooltip("[X] — 이 창과 상점가를 함께 닫는다. [←]는 UIWndBase의 닫기 버튼(mBtnClose)에 연결한다.")]
    [SerializeField] private UIButtonEx mBtnCloseAll;

    [Header("List")]
    [SerializeField] private UIFurnitureCategoryTabs mCategoryTabs;
    [SerializeField] private ScrollRect mScrollRect;
    [Tooltip("카드가 들어갈 그리드(GridLayoutGroup)")]
    [SerializeField] private Transform mGridContent;
    [Tooltip("카드 템플릿(꺼 둔다)")]
    [SerializeField] private UIShopFurnitureCard mCardTemplate;
    [Tooltip("이 분류에 가구가 없을 때 문구")]
    [SerializeField] private TextMeshProUGUI mTextEmpty;

    [Header("Detail")]
    [SerializeField] private GameObject mDetailRoot;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private Image mImgPreview;
    [Tooltip("색 선택 줄(색 목록이 없는 가구면 숨긴다)")]
    [SerializeField] private GameObject mSwatchRoot;
    [SerializeField] private UIShopFurnitureSwatch mSwatchTemplate;
    [SerializeField] private TextMeshProUGUI mTextColorName;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [SerializeField] private TextMeshProUGUI mTextSize;
    [SerializeField] private TextMeshProUGUI mTextPlace;
    [SerializeField] private TextMeshProUGUI mTextOwned;
    [SerializeField] private UIButtonEx mBtnMinus;
    [SerializeField] private UIButtonEx mBtnPlus;
    [SerializeField] private TextMeshProUGUI mTextQuantity;
    [SerializeField] private TextMeshProUGUI mTextTotal;
    [SerializeField] private UIButtonEx mBtnBuy;
    [SerializeField] private TextMeshProUGUI mTextBuy;

    private readonly List<UIShopFurnitureCard> mCards = new List<UIShopFurnitureCard>();
    private readonly List<UIShopFurnitureSwatch> mSwatches = new List<UIShopFurnitureSwatch>();
    private UIScrollFurnitureData mSelected;
    private int mColorIndex;
    private int mQuantity = 1;

    public override eUIType GetUIType() => eUIType.PopupShopFurniture;

    public override void Init()
    {
        base.Init();

        if (mCardTemplate != null)
            mCardTemplate.gameObject.SetActive(false);
        if (mSwatchTemplate != null)
            mSwatchTemplate.gameObject.SetActive(false);

        if (mCategoryTabs != null)
            mCategoryTabs.Init(_ => RefreshList(true));

        if (mBtnCloseAll != null)
            mBtnCloseAll.OnSubscribeOnClick(OnClickCloseAll).AddTo(this);
        mBtnMinus.OnSubscribeOnClick(() => ChangeQuantity(-1)).AddTo(this);
        mBtnPlus.OnSubscribeOnClick(() => ChangeQuantity(1)).AddTo(this);
        mBtnBuy.OnSubscribeOnClick(OnClickBuy).AddTo(this);

        // 보유 수가 바뀌면(다른 화면에서 산 경우 포함) 카드의 "보유" 표시까지 다시 그리고,
        // 골드가 바뀌면(영업 중 매 판매) 상세의 합계·구매 버튼만 다시 그린다.
        GameInstance.Model.Placement.InventoryVersion
            .Where(_ => gameObject.activeInHierarchy)
            .Subscribe(_ => RefreshList(false))
            .AddTo(this);
        var gold = GameInstance.Model.Item.GetWealth(CTable.eMoneyType.Gold);
        if (gold != null)
        {
            gold.Count
                .Where(_ => gameObject.activeInHierarchy)
                .Subscribe(_ => RefreshDetail())
                .AddTo(this);
        }
    }

    public override void Open()
    {
        base.Open();

        // 매번 전체 탭 · 첫 가구 선택으로 시작한다.
        mSelected = null;
        if (mCategoryTabs != null)
            mCategoryTabs.Select(CTable.eFurnitureCategory.All);
        else
            RefreshList(true);
    }

    public void Set(Param param)
    {
    }

    protected override void OnLanguageChanged() => RefreshList(false);

    // resetScroll: 탭을 바꿨을 때 맨 위로. 선택은 같은 가구가 목록에 있으면 유지하고, 없으면 첫 가구를 고른다.
    private void RefreshList(bool resetScroll)
    {
        var category = mCategoryTabs != null ? mCategoryTabs.Selected : CTable.eFurnitureCategory.All;
        var dataList = GameInstance.Model.Placement.BuildFurnitureShopData(category);

        var keep = mSelected != null ? dataList.Find(data => data.Tid == mSelected.Tid && data.IsSub == mSelected.IsSub) : null;
        if (keep == null)
        {
            mColorIndex = 0;
            mQuantity = 1;
        }
        mSelected = keep ?? (dataList.Count > 0 ? dataList[0] : null);

        for (int i = 0; i < dataList.Count; i++)
        {
            var card = GetOrCreateCard(i);
            card.gameObject.SetActive(true);
            card.Set(dataList[i], dataList[i] == mSelected);
        }
        for (int i = dataList.Count; i < mCards.Count; i++)
            mCards[i].gameObject.SetActive(false);

        if (mTextEmpty != null)
        {
            mTextEmpty.gameObject.SetActive(dataList.Count == 0);
            mTextEmpty.SetTextEx(Localize.Get("Placement_EmptyCategory"));
        }

        if (resetScroll && mScrollRect != null)
            mScrollRect.verticalNormalizedPosition = 1f;

        RefreshDetail();
    }

    private UIShopFurnitureCard GetOrCreateCard(int index)
    {
        if (index < mCards.Count)
            return mCards[index];

        var card = Instantiate(mCardTemplate, mGridContent);
        card.Init(OnClickCard);
        mCards.Add(card);
        return card;
    }

    private void OnClickCard(UIShopFurnitureCard card)
    {
        if (card.Data == null || (mSelected != null && card.Data.Tid == mSelected.Tid && card.Data.IsSub == mSelected.IsSub))
            return;

        mSelected = card.Data;
        mColorIndex = 0;
        mQuantity = 1;
        foreach (var other in mCards)
            other.SetSelected(other.gameObject.activeSelf && other.Data == mSelected);
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (mDetailRoot != null)
            mDetailRoot.SetActive(mSelected != null);
        if (mSelected == null)
            return;

        var placement = GameInstance.Model.Placement;
        int tid = mSelected.Tid;
        bool isSub = mSelected.IsSub;
        var visual = placement.GetFurnitureVisual(tid, isSub);
        bool hasColors = visual != null && visual.HasColorVariants;
        if (!hasColors)
            mColorIndex = 0;

        mTextName.SetTextEx(mSelected.Name);

        var preview = placement.GetFurnitureIcon(tid, isSub, mColorIndex);
        mImgPreview.sprite = preview;
        mImgPreview.preserveAspect = true;
        mImgPreview.enabled = preview != null;

        RefreshSwatches(visual, hasColors);

        bool hasDesc = !string.IsNullOrEmpty(mSelected.Desc);
        mTextDesc.gameObject.SetActive(hasDesc);
        mTextDesc.SetTextEx(mSelected.Desc);

        mTextSize.SetTextEx(Localize.Format("Placement_SizeCells", mSelected.Width, mSelected.Height));
        mTextPlace.SetTextEx(PlacementModel.GetUsePlaceText(tid, isSub));

        // 이미 산 바닥타일·벽지는 더 살 것이 없고(수량 1 고정), 나머지는 고른 색의 보유 수를 보여 준다.
        bool isOwnedUnlimited = placement.IsUnlimitedUnlocked(tid, isSub);
        bool isUnlimited = PlacementModel.IsUnlimitedFurniture(tid, isSub);
        if (isUnlimited)
            mQuantity = 1;
        mTextOwned.SetTextEx(isOwnedUnlimited
            ? Localize.Get("Placement_Owned")
            : Localize.Format("Common_CountPiece", placement.GetOwnedCount(tid, isSub, mColorIndex)));

        mTextQuantity.SetTextEx(mQuantity.ToString());
        mBtnMinus.interactable = !isUnlimited && mQuantity > 1;
        mBtnPlus.interactable = !isUnlimited && mQuantity < MAX_QUANTITY;

        long total = mSelected.Price * mQuantity;
        var gold = GameInstance.Model.Item.GetWealth(CTable.eMoneyType.Gold);
        bool canAfford = gold != null && gold.Count.Value >= total;
        mTextTotal.SetTextEx($"{total:N0} G");
        mTextTotal.color = canAfford || isOwnedUnlimited ? TOTAL_NORMAL_COLOR : TOTAL_SHORT_COLOR;

        // 골드가 모자라도 눌러서 "골드가 부족해요" 안내를 받게 둔다. 이미 산 타일·벽지만 막는다.
        mBtnBuy.interactable = !isOwnedUnlimited;
        mTextBuy.SetTextEx(Localize.Get(isOwnedUnlimited ? "Shop_FurnitureOwnedUnlimited" : "Shop_FurniturePurchase"));
    }

    private void RefreshSwatches(FurnitureVisualData visual, bool hasColors)
    {
        if (mSwatchRoot != null)
            mSwatchRoot.SetActive(hasColors);
        if (mTextColorName != null)
        {
            mTextColorName.gameObject.SetActive(hasColors);
            mTextColorName.SetTextEx(hasColors ? visual.GetColorName(mColorIndex) : string.Empty);
        }
        if (!hasColors || mSwatchTemplate == null)
            return;

        int count = visual.ColorCount;
        for (int i = 0; i < count; i++)
        {
            if (i >= mSwatches.Count)
            {
                var swatch = Instantiate(mSwatchTemplate, mSwatchTemplate.transform.parent);
                swatch.Init(OnClickSwatch);
                mSwatches.Add(swatch);
            }
            mSwatches[i].gameObject.SetActive(true);
            mSwatches[i].Set(i, visual.GetSwatch(i), i == mColorIndex);
        }
        for (int i = count; i < mSwatches.Count; i++)
            mSwatches[i].gameObject.SetActive(false);
    }

    private void OnClickSwatch(int colorIndex)
    {
        if (colorIndex == mColorIndex)
            return;

        mColorIndex = colorIndex;
        RefreshDetail();
    }

    private void ChangeQuantity(int delta)
    {
        mQuantity = Mathf.Clamp(mQuantity + delta, 1, MAX_QUANTITY);
        RefreshDetail();
    }

    private void OnClickBuy()
    {
        if (mSelected == null)
            return;

        var placement = GameInstance.Model.Placement;
        if (!placement.TryPurchaseToStorage(mSelected.Tid, mSelected.IsSub, mColorIndex, mQuantity))
        {
            // 골드 부족일 때만 알리고, 그 밖의 실패(이미 산 타일·벽지, 테이블에서 빠진 가구)는 화면만 다시 그린다.
            var gold = GameInstance.Model.Item.GetWealth(CTable.eMoneyType.Gold);
            if (gold != null && gold.Count.Value < (long)mSelected.Price * mQuantity)
                GameInstance.Model.Notice.Push(eNoticeType.Business, Localize.Get("Common_NotEnoughGold"));
            RefreshList(false);
            return;
        }

        string colorName = placement.GetColorName(mSelected.Tid, mSelected.IsSub, mColorIndex);
        string name = string.IsNullOrEmpty(colorName) ? mSelected.Name : Localize.Format("Shop_FurnitureWithColor", mSelected.Name, colorName);
        GameInstance.Model.Notice.Push(eNoticeType.Business, Localize.Format("Shop_FurniturePurchased", name, mQuantity));

        // 보유 수 변경(InventoryVersion)으로 목록·상세가 다시 그려진다. 수량은 1로 되돌린다.
        mQuantity = 1;
        RefreshDetail();
    }

    private void OnClickCloseAll()
    {
        SelfClose();
        GameInstance.UI.Close(eUIType.PopupShopStreet);
    }
}
