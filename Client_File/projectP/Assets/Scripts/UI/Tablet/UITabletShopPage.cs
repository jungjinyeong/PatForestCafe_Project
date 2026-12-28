using System;
using System.Collections.Generic;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 태블릿의 상점 화면(찍찍이·똘이 공용). 무엇을 파는지는 IShopCatalog가 정한다.
public class UITabletShopPage : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;

    [Header("Tab")]
    [Tooltip("탭은 네 개까지. 남는 것은 끈다.")]
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private GameObject mCategoryRoot;
    [SerializeField] private UITabBar mCategories;

    [Header("List")]
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;

    [Header("Detail")]
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UIInfoRow mRowPrice;
    [SerializeField] private UIInfoRow mRowState;
    [SerializeField] private TextMeshProUGUI mTextComment;
    [SerializeField] private UIActionButton mBtnBuy;

    [Header("Count Buy")]
    [Tooltip("수량과 버튼 두 개. 가구처럼 수량을 골라 사는 상품일 때만 보인다.")]
    [SerializeField] private GameObject mCountRoot;
    [SerializeField] private UIButtonEx mBtnDecrease;
    [SerializeField] private UIButtonEx mBtnIncrease;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [SerializeField] private UIInfoRow mRowCost;
    [SerializeField] private UIActionButton mBtnBuyOnly;
    [SerializeField] private UIActionButton mBtnPlace;

    private UITemplateList<UIItemCell> mCells;
    private IShopCatalog mCatalog;
    private List<int> mIds = new List<int>();
    private int mSelectedId;
    private int mCount = 1;
    private Action<int> mOnTabChanged;

    public void Init(Action<int> onTabChanged)
    {
        mOnTabChanged = onTabChanged;
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mTabs.Init(tab =>
        {
            mOnTabChanged(tab);
            SelectTab(tab, 0);
        });
        mCategories.Init(_ => RebuildList(0));
        mBtnDecrease.OnSubscribeOnClick(() => StepCount(-1)).AddTo(this);
        mBtnIncrease.OnSubscribeOnClick(() => StepCount(1)).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, RefreshDetail);
    }

    // itemId: 처음부터 골라 둘 상품. 목록에 없으면 첫 상품을 고른다.
    public void Open(IShopCatalog catalog, int tab, int itemId)
    {
        mCatalog = catalog;
        for (int i = 0; i < mTabs.Count; i++)
        {
            mTabs.SetVisible(i, i < catalog.TabCount);
            if (i < catalog.TabCount)
                mTabs.SetText(i, catalog.GetTabName(i));
        }
        SelectTab(Mathf.Clamp(tab, 0, catalog.TabCount - 1), itemId);
    }

    private void SelectTab(int tab, int itemId)
    {
        mTabs.Mark(tab);
        int categoryCount = mCatalog.GetCategoryCount(tab);
        mCategoryRoot.SetActive(categoryCount > 0);
        for (int i = 0; i < categoryCount; i++)
            mCategories.SetText(i, mCatalog.GetCategoryName(tab, i));
        mCategories.Mark(0);
        RebuildList(itemId);
    }

    private void RebuildList(int itemId)
    {
        mIds = mCatalog.GetIds(mTabs.Selected, mCategories.Selected);
        mSelectedId = mIds.Contains(itemId) ? itemId : mIds.Count > 0 ? mIds[0] : 0;
        mCount = 1;
        RefreshCells();
        RefreshDetail();
        mScroll.verticalNormalizedPosition = 1f;
        ScrollTo(mIds.IndexOf(mSelectedId));
    }

    private void RefreshCells() => mCells.Show(mIds, (cell, id) =>
    {
        var goods = mCatalog.Create(mTabs.Selected, id);
        cell.Set(goods.Icon, goods.Name, () => Select(id), id == mSelectedId, goods.IsShadow);
        cell.SetIconText(goods.IconText);
    });

    private void Select(int id)
    {
        mSelectedId = id;
        mCount = 1;
        for (int i = 0; i < mIds.Count; i++)
            mCells[i].SetSelected(mIds[i] == id);
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (!mIds.Contains(mSelectedId))
            return;

        var goods = mCatalog.Create(mTabs.Selected, mSelectedId);
        mIcon.Set(goods.Icon, goods.IsShadow);
        mTextIcon.SetTextEx(goods.IconText);
        mTextName.SetTextEx(goods.Name);
        mRowPrice.gameObject.SetActive(goods.Price > 0);
        mRowPrice.Set(Localize.Get("Shop_Price"), TextFormat.Gold(goods.Price), GameInstance.Model.Item.Gold < goods.Price ? UIColors.WARN : UIColors.TEXT);
        mRowState.Set(goods.StateLabel, goods.StateValue);
        mTextComment.SetTextEx(goods.Comment);
        mBtnBuy.gameObject.SetActive(goods.CountBuy == null);
        mCountRoot.SetActive(goods.CountBuy != null);
        if (goods.CountBuy != null)
            RefreshCountBuy(goods);
        else
            mBtnBuy.Set(goods.ButtonText, () => Buy(goods), goods.LockReason);
    }

    // 고른 수량만큼 쓸 골드를 버튼 위에 보여 준다.
    private void RefreshCountBuy(ShopGoods goods)
    {
        var buy = goods.CountBuy;
        mCount = Mathf.Clamp(mCount, 1, buy.MaxCount);
        mBtnDecrease.interactable = mCount > 1;
        mBtnIncrease.interactable = mCount < buy.MaxCount;
        mTextCount.SetTextEx(Localize.Format("Common_Count", mCount));
        mRowCost.Set(Localize.Get("Shop_Cost"), "-" + TextFormat.Gold(goods.Price * mCount), goods.LockReason != null ? UIColors.WARN : UIColors.TEXT);
        mBtnBuyOnly.Set(Localize.Get("Shop_BtnBuyOnly"), () => ApplyCount(buy.OnBuy), goods.LockReason);
        mBtnPlace.Set(Localize.Get("Shop_BtnPlace"), () => ApplyCount(buy.OnPlace), buy.PlaceLockReason ?? goods.LockReason);
    }

    private void StepCount(int step)
    {
        mCount += step;
        RefreshDetail();
    }

    private void ApplyCount(Action<int> onBuy)
    {
        int count = mCount;
        mCount = 1;
        onBuy(count);
        if (isActiveAndEnabled)
            RefreshDetail();
    }

    private void Buy(ShopGoods goods)
    {
        if (goods.ConfirmMessage != null)
            LobbyNavigator.Confirm(goods.ConfirmMessage, () => Apply(goods));
        else
            Apply(goods);
    }

    private void Apply(ShopGoods goods)
    {
        goods.OnBuy();
        if (!isActiveAndEnabled)
            return;
        RefreshCells();
        RefreshDetail();
    }

    // 다른 화면에서 고른 상품이 목록 아래쪽에 있으면 보이는 곳까지 내린다.
    private void ScrollTo(int index)
    {
        if (index <= 0)
            return;
        Canvas.ForceUpdateCanvases();
        var content = mScroll.content;
        float hidden = content.rect.height - mScroll.viewport.rect.height;
        if (hidden <= 0f)
            return;
        float cellTop = -((RectTransform)mCells[index].transform).anchoredPosition.y - ((RectTransform)mCells[index].transform).rect.height;
        mScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(cellTop / hidden);
    }
}
