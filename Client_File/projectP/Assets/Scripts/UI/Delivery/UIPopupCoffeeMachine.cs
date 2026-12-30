using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 배달 커피머신(프리팹 UI_Popup_CoffeeMachine, 전체 화면). 수락한 주문서를 보며 음료를 만들어 픽업대에 놓고 둘기에게 맡긴다.
// 매장 음료는 계산대에서 저절로 만들어지므로 이 화면을 쓰지 않는다. 보는 동안 영업 시계는 멈춘다.
public class UIPopupCoffeeMachine : UIWndBase, IUIParam<UIPopupCoffeeMachine.Param>
{
    public struct Param
    {
        // 처음부터 골라 둘 주문서. null이면 첫 주문서.
        public DeliveryOrderData Order;
    }

    private const float REFRESH_SECONDS = 0.25f;
    private const int EXTRA_TAB = 1;

    private static readonly eDrinkTempType[] TEMPS = { eDrinkTempType.Hot, eDrinkTempType.Ice };

    [Header("Order")]
    [SerializeField] private UIOrderSlip mSlipTemplate;
    [SerializeField] private GameObject mEmptyOrder;

    [Header("Drink")]
    [SerializeField] private UIItemCell mDrinkTemplate;

    [Header("Ingredient")]
    [Tooltip("기본 / 추가.")]
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private GameObject mBaseRoot;
    [SerializeField] private UIItemCell[] mBaseCells;
    [SerializeField] private GameObject mExtraRoot;
    [Tooltip("추가 재료 한 칸. 누르면 고르는 창이 뜬다.")]
    [SerializeField] private UIItemCell mExtraTemplate;
    [Tooltip("HOT / ICE.")]
    [SerializeField] private UITabBar mTemps;

    [Header("Strength")]
    [Tooltip("세기 한 줄. 고른 음료의 재료에 맞는 항목만 나온다.")]
    [SerializeField] private UIStrengthRow mStrengthTemplate;
    [Tooltip("음료를 고르기 전의 안내.")]
    [SerializeField] private GameObject mEmptyStrength;
    [SerializeField] private UIActionButton mBtnMake;

    [Header("Pickup")]
    [SerializeField] private UIMachineCup[] mCups;
    [SerializeField] private TextMeshProUGUI mTextCup;
    [SerializeField] private UIActionButton mBtnSend;
    [SerializeField] private UIActionButton mBtnDiscard;
    [Tooltip("끄는 동안 커서를 따라오는 컵.")]
    [SerializeField] private UIPixelIcon mDragIcon;

    private UIDoveSendScene mSendScene;
    private UITemplateList<UIOrderSlip> mSlips;
    private UITemplateList<UIItemCell> mDrinkCells;
    private UITemplateList<UIItemCell> mExtraCells;
    private UITemplateList<UIStrengthRow> mStrengthRows;
    private List<DeliveryOrderData> mOrders = new List<DeliveryOrderData>();
    private DeliveryOrderData mOrder;
    // 지금 고르고 있는 조건. 만들면 그대로 컵이 되고 새로 만든다. 음료를 고르기 전에는 DrinkTid가 0.
    private DeliveryCupData mCraft = new DeliveryCupData();
    private DeliveryCupData mCup;
    // 컵을 눌러 보낼 주문서를 고르는 중.
    private bool mIsSending;

    private static DeliveryModel Delivery => GameInstance.Model.Delivery;

    public override eUIType GetUIType() => eUIType.PopupCoffeeMachine;

    public override void Init()
    {
        base.Init();
        mSlips = new UITemplateList<UIOrderSlip>(mSlipTemplate);
        mDrinkCells = new UITemplateList<UIItemCell>(mDrinkTemplate);
        mExtraCells = new UITemplateList<UIItemCell>(mExtraTemplate);
        mStrengthRows = new UITemplateList<UIStrengthRow>(mStrengthTemplate);

        mTabs.Init(_ => Refresh());
        mTemps.Init(index => { mCraft.Temp = TEMPS[index]; Refresh(); });
        foreach (var slot in mCups)
        {
            var cup = slot;
            cup.Init(() => OnClickCup(cup.Cup), position => DragCup(cup.Cup, position), position => DropCup(cup.Cup, position));
        }

        // 보내는 연출. 프리팹 편집 없이 런타임에 맨 위에 붙인다.
        mSendScene = UIDoveSendScene.Create((RectTransform)transform, mTextCup);

        Delivery.Changed.Where(_ => isActiveAndEnabled).Subscribe(_ => Refresh()).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
    }

    public void Set(Param param) => mOrder = param.Order;

    public override void Open()
    {
        base.Open();
        GameInstance.Time.SetBusinessPaused(this, true);
        GameInstance.UI.HudController.SetTopbarVisible(false);

        mIsSending = false;
        mCup = Delivery.Cups.LastOrDefault();
        mDragIcon.gameObject.SetActive(false);
        mTabs.Mark(0);
        ResetCraft();
        Refresh();
    }

    // 만들던 재료는 비우고, 주문서와 픽업대의 컵은 그대로 둔다.
    private void OnDisable()
    {
        mSendScene?.Stop();
        // 게임을 끄는 중에는 매니저가 먼저 없어질 수 있다.
        if (GameInstance.Time == null || GameInstance.UI == null)
            return;
        GameInstance.Time.SetBusinessPaused(this, false);
        GameInstance.UI.HudController.SetTopbarVisible(true);
    }

    protected override void OnLanguageChanged() => Refresh();

    private void ResetCraft()
    {
        mCraft = new DeliveryCupData();
        ClearExtras();
        mTemps.Mark(0);
        mCraft.Temp = TEMPS[0];
    }

    private void ClearExtras()
    {
        mCraft.Extras.Clear();
        mCraft.Extras.AddRange(Enumerable.Repeat(0, DeliveryModel.GetExtras().Count));
    }

    private void Refresh()
    {
        RefreshOrders();
        RefreshDrinks();
        RefreshIngredients();
        RefreshStrengths();
        RefreshMake();
        RefreshCups();
    }

    #region 주문서

    private void RefreshOrders()
    {
        mOrders = Delivery.AcceptedOrders.ToList();
        if (!mOrders.Contains(mOrder))
            mOrder = mOrders.FirstOrDefault();

        mEmptyOrder.SetActive(mOrders.Count == 0);
        mSlips.Show(mOrders, (slip, order) => slip.Set(order, order == mOrder ? mCraft : null, order == mOrder, mIsSending, () => OnClickOrder(order)));
    }

    private void OnClickOrder(DeliveryOrderData order)
    {
        mOrder = order;
        if (mIsSending)
            Send(mCup, order);
        Refresh();
    }

    #endregion

    #region 음료와 재료

    private void RefreshDrinks()
    {
        var drink = GameInstance.Model.Drink;
        var groups = GameInstance.Model.RecipeBook.GetDiscoveredTids().Where(tid => drink.Get(tid) != null).Select(drink.GetGroupTid).Distinct().OrderBy(tid => tid).ToList();
        mDrinkCells.Show(groups, (cell, tid) =>
        {
            int resultTid = drink.GetVariant(tid, mCraft.Temp);
            var lacking = drink.GetLackingIngredients(resultTid);
            cell.Set(drink.GetIcon(resultTid), drink.GetBaseName(tid), () => OnClickDrink(tid, lacking), tid == mCraft.DrinkTid);
            cell.SetDim(lacking.Count > 0);
        });
    }

    private void OnClickDrink(int drinkTid, List<int> lacking)
    {
        mCraft.DrinkTid = drinkTid;
        if (lacking.Count > 0)
            GameInstance.Model.Alert.ShowRefusal(Localize.Format("Delivery_Lack", GetNames(lacking)));
        Refresh();
    }

    private void RefreshIngredients()
    {
        var storage = GameInstance.Model.Storage;
        int extraKinds = mCraft.GetExtraIndexes().Count;
        mTabs.SetText(0, Localize.Get("Delivery_TabBase"));
        mTabs.SetText(EXTRA_TAB, extraKinds > 0 ? $"{Localize.Get("Delivery_TabExtra")} {extraKinds}" : Localize.Get("Delivery_TabExtra"));
        bool isExtra = mTabs.Selected == EXTRA_TAB;
        mBaseRoot.SetActive(!isExtra);
        mExtraRoot.SetActive(isExtra);

        var bases = GameInstance.Model.Drink.GetBaseIngredientTids(mCraft.DrinkTid).GroupBy(tid => tid).Select(g => (tid: g.Key, count: g.Count())).ToList();
        for (int i = 0; i < mBaseCells.Length; i++)
        {
            bool isFilled = i < bases.Count;
            int tid = isFilled ? bases[i].tid : 0;
            bool isEmptyCup = mCraft.DrinkTid == 0;
            mBaseCells[i].Set(isFilled ? storage.GetIcon(tid) : isEmptyCup ? GameIcons.Get("lab_plus") : null, null, () => ShowToast(GetSlotText(tid, isEmptyCup)));
            mBaseCells[i].SetCount(isFilled && bases[i].count > 1 ? $"×{bases[i].count}" : string.Empty);
            mBaseCells[i].SetDim(isFilled && !storage.HasEnough(tid, bases[i].count));
        }

        var extras = DeliveryModel.GetExtras();
        var picked = mCraft.GetExtraIndexes();
        mExtraCells.Show(Balance.DeliveryExtraMax, (cell, i) =>
        {
            if (i >= picked.Count)
            {
                cell.Set(GameIcons.Get("lab_plus"), string.Empty, () => OpenExtra(UIPopupDrinkExtra.NONE));
                return;
            }
            int index = picked[i];
            var extra = extras[index];
            int level = mCraft.GetExtra(index);
            cell.Set(DeliveryModel.GetExtraIcon(extra), extra.Name, () => OpenExtra(index), true);
            cell.SetCount(Localize.Get(level == 1 ? "Delivery_Small" : "Delivery_Large"));
            cell.SetDim(!DeliveryModel.HasExtra(extra, level));
        });
    }

    // 고른 재료에 맞는 세기만 보여 준다. 음료를 바꿔도 같은 항목의 단계는 남는다.
    private void RefreshStrengths()
    {
        var strengths = DeliveryModel.GetStrengths(mCraft.DrinkTid);
        mEmptyStrength.SetActive(strengths.Count == 0);
        mStrengthRows.Show(strengths, (row, strength) => row.Set(strength, mCraft.GetStrength(strength.Tid), level =>
        {
            mCraft.Strengths[strength.Tid] = level;
            Refresh();
        }));
    }

    // 기본 재료는 레시피대로 들어가 바꿀 수 없으므로, 누르면 무엇인지만 알려 준다.
    private static string GetSlotText(int tid, bool isEmptyCup)
    {
        if (tid == 0)
            return Localize.Get(isEmptyCup ? "Delivery_PickDrinkInfo" : "Delivery_SlotEnd");
        var item = GameInstance.Model.Storage.Get(tid);
        return item.IsInfinite ? item.Name : Localize.Format("Delivery_SlotStock", item.Name, item.Count.Value);
    }

    // 추가 재료 고르기 창을 커피머신 위에 띄운다. index: 바꿀 재료(빈 칸이면 NONE).
    private void OpenExtra(int index)
    {
        GameInstance.Sound.PlayUI(eUISound.Open);
        UIMgr.Open<UIPopupDrinkExtra, UIPopupDrinkExtra.Param>(eUIType.PopupDrinkExtra, new UIPopupDrinkExtra.Param { Craft = mCraft, Index = index, OnChanged = Refresh });
    }

    private void RefreshMake()
    {
        string reason = null;
        if (mCraft.DrinkTid == 0)
        {
            reason = Localize.Get("Delivery_PickDrink");
        }
        else if (Delivery.IsCupFull)
        {
            reason = Localize.Get("Delivery_CupFull");
        }
        else
        {
            var lacking = DeliveryModel.GetLackingIngredients(mCraft);
            if (lacking.Count > 0)
                reason = Localize.Format("Delivery_Lack", GetNames(lacking));
        }
        mBtnMake.Set(Localize.Get("RecipeLab_BtnMake"), Make, reason);
    }

    private void Make()
    {
        var cup = mCraft;
        if (!Delivery.TryMake(cup))
            return;
        GameInstance.Sound.PlayUI(eUISound.Get);

        // 같은 음료를 이어서 만들 수 있도록 음료와 세기는 두고 추가 재료만 비운다.
        mCraft = new DeliveryCupData { DrinkTid = cup.DrinkTid, Temp = cup.Temp };
        foreach (var strength in cup.Strengths)
            mCraft.Strengths[strength.Key] = strength.Value;
        ClearExtras();
        mTabs.Mark(0);
        mCup = cup;
        Refresh();
    }

    private static string GetNames(List<int> tids) => string.Join(", ", tids.Select(GameInstance.Model.Storage.GetName));

    #endregion

    #region 픽업대

    private void RefreshCups()
    {
        var cups = Delivery.Cups;
        if (!cups.Contains(mCup))
        {
            mCup = cups.LastOrDefault();
            mIsSending = false;
        }
        for (int i = 0; i < mCups.Length; i++)
            mCups[i].Set(i < cups.Count ? cups[i] : null, i < cups.Count && cups[i] == mCup);

        mTextCup.SetTextEx(mIsSending ? Localize.Get("Delivery_PickOrder") : mCup != null ? mCup.DrinkName : Localize.Get("Delivery_NoCup"));
        mBtnSend.Set(Localize.Get("Delivery_BtnSend"), () => Send(mCup, mOrder),
            mCup == null ? Localize.Get("Delivery_NothingToSend") : mOrder == null ? Localize.Get("Delivery_NoOrder") : null);
        mBtnDiscard.Set(Localize.Get("Delivery_BtnDiscard"), Discard, mCup == null ? string.Empty : null);
    }

    // 컵을 누르면 주문서마다 "여기로 보내기"가 뜬다. 다시 누르면 취소한다.
    private void OnClickCup(DeliveryCupData cup)
    {
        mIsSending = mOrders.Count > 0 && !(mIsSending && cup == mCup);
        mCup = cup;
        Refresh();
    }

    private void DragCup(DeliveryCupData cup, Vector2 screenPosition)
    {
        mCup = cup;
        if (!mDragIcon.gameObject.activeSelf)
        {
            mDragIcon.gameObject.SetActive(true);
            mDragIcon.Set(GameInstance.Model.Drink.GetIcon(cup.ResultTid));
            mIsSending = mOrders.Count > 0;
            Refresh();
        }
        mDragIcon.transform.position = screenPosition;
    }

    private void DropCup(DeliveryCupData cup, Vector2 screenPosition)
    {
        mDragIcon.gameObject.SetActive(false);
        mIsSending = false;
        for (int i = 0; i < mOrders.Count; i++)
        {
            if (mSlips[i].Contains(screenPosition))
            {
                Send(cup, mOrders[i]);
                break;
            }
        }
        Refresh();
    }

    // 조건이 달라도 보낼 수 있다. 리뷰는 잠시 뒤 온다.
    private void Send(DeliveryCupData cup, DeliveryOrderData order)
    {
        mIsSending = false;
        // 보내는 순간 컵과 주문서가 화면에서 사라지므로 자리를 먼저 적어 둔다.
        var cupSlot = mCups.FirstOrDefault(c => c.Cup == cup);
        int slipIndex = mOrders.IndexOf(order);
        if (!Delivery.Send(cup, order))
            return;
        GameInstance.Sound.PlayUI(eUISound.Done);
        if (cupSlot != null && slipIndex >= 0)
            mSendScene.Play(GameInstance.Model.Drink.GetIcon(cup.ResultTid), (RectTransform)cupSlot.transform, (RectTransform)mSlips[slipIndex].transform);
    }

    private void Discard()
    {
        Delivery.Discard(mCup);
        GameInstance.Sound.PlayUI(eUISound.Close);
    }

    #endregion

    private static void ShowToast(string text) => GameInstance.Model.Alert.ShowToast(text);
}
