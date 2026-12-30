using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 배달 음료의 추가 재료 고르기(프리팹 UI_Popup_DrinkExtra). 커피머신 위에 떠서 재료 하나와 양을 고른다.
// 재료를 넣은 칸에서 열면 그 재료를 바꾸거나 뺀다.
public class UIPopupDrinkExtra : UIWndBase, IUIParam<UIPopupDrinkExtra.Param>
{
    public const int NONE = -1;

    public struct Param
    {
        public DrinkCraftData Craft;
        // 바꿀 추가 재료(DeliveryExtra.csv 순서). 빈 칸에서 열면 NONE.
        public int Index;
        public Action OnChanged;
    }

    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;

    [Header("Selected")]
    [SerializeField] private TextMeshProUGUI mTextSelected;
    [Tooltip("조금 / 많이.")]
    [SerializeField] private UITabBar mAmounts;
    [SerializeField] private UIActionButton mBtnRemove;
    [SerializeField] private UIActionButton mBtnOk;

    private UITemplateList<UIItemCell> mCells;
    private Param mParam;
    private int mSelected;

    private int Level => mAmounts.Selected + 1;

    public override eUIType GetUIType() => eUIType.PopupDrinkExtra;

    public override void Init()
    {
        base.Init();
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mAmounts.Init(_ => Refresh());
    }

    public void Set(Param param) => mParam = param;

    public override void Open()
    {
        base.Open();
        mSelected = mParam.Index;
        mAmounts.Mark(mSelected == NONE ? 0 : mParam.Craft.GetExtra(mSelected) - 1);
        mScroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    protected override void OnLanguageChanged() => Refresh();

    private void Refresh()
    {
        var storage = GameInstance.Model.Storage;
        var extras = DeliveryModel.GetExtras();
        // 다른 칸에 이미 넣은 재료는 빼고 보여 준다.
        List<int> indexes = Enumerable.Range(0, extras.Count).Where(i => i == mParam.Index || mParam.Craft.GetExtra(i) == 0).ToList();
        mCells.Show(indexes, (cell, index) =>
        {
            var extra = extras[index];
            cell.Set(DeliveryModel.GetExtraIcon(extra), extra.Name, () => Select(index), index == mSelected);
            cell.SetCount(extra.IngredientTid == 0 ? string.Empty : storage.GetCount(extra.IngredientTid).ToString());
            cell.SetDim(!DeliveryModel.HasExtra(extra, 1));
        });

        mBtnRemove.gameObject.SetActive(mParam.Index != NONE);
        mBtnRemove.Set(Localize.Get("Delivery_BtnRemoveExtra"), () => Apply(NONE));
        if (mSelected == NONE)
        {
            mTextSelected.SetTextEx(Localize.Get("Delivery_PickExtra"));
            mBtnOk.Set(Localize.Get("Delivery_BtnAddExtra"), null, Localize.Get("Delivery_PickExtra"));
            return;
        }

        var selected = extras[mSelected];
        mTextSelected.SetTextEx(selected.IngredientTid == 0 ? selected.Name
            : Localize.Format("Delivery_ExtraNeed", selected.Name, DeliveryModel.GetExtraCount(selected, Level)));
        mBtnOk.Set(Localize.Get("Delivery_BtnAddExtra"), () => Apply(mSelected),
            DeliveryModel.HasExtra(selected, Level) ? null : Localize.Format("Delivery_Lack", selected.Name));
    }

    private void Select(int index)
    {
        if (!DeliveryModel.HasExtra(DeliveryModel.GetExtras()[index], 1))
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NoStock"));
            return;
        }
        mSelected = index;
        Refresh();
    }

    // 원래 칸의 재료를 빼고 고른 재료를 넣는다. NONE이면 빼기만 한다.
    private void Apply(int index)
    {
        if (mParam.Index != NONE)
            mParam.Craft.Extras[mParam.Index] = 0;
        if (index != NONE)
            mParam.Craft.Extras[index] = Level;
        SelfClose();
        mParam.OnChanged();
    }
}
