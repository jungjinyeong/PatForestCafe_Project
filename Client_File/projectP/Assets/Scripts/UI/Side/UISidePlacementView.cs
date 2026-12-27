using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 가구 패널. 이 메뉴를 보는 동안이 배치 모드다. 고른 가구의 정보와 회수, 가진 가구, 배치 끝내기가 있다.
// 되돌리기·초기화·배치 수는 상단 바(UIPlacementActionBar)에 있다.
public class UISidePlacementView : UISideView
{
    [Header("Selected")]
    [SerializeField] private GameObject mSelectedRoot;
    [SerializeField] private GameObject mEmptyRoot;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UIInfoRow mRowSize;
    [SerializeField] private UIInfoRow mRowOwned;
    [SerializeField] private UIInfoRow mRowPlace;
    [SerializeField] private UIActionButton mBtnRetrieve;

    [Header("Owned")]
    [Tooltip("탭 순서 = eFurniturePlaceGroup.")]
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;
    [SerializeField] private GameObject mEmptyList;

    [Header("Bottom")]
    [SerializeField] private UIPlacementControlGuide mControlGuide;
    [SerializeField] private UIButtonEx mBtnDone;

    private UITemplateList<UIItemCell> mCells;

    public override void Init()
    {
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mTabs.Init(_ => OnSelectTab());
        mControlGuide.Init();
        mBtnDone.OnSubscribeOnClick(() => GameInstance.Model.Placement.SetEditMode(false)).AddTo(this);

        var placement = GameInstance.Model.Placement;
        placement.Selected.AsUnitObservable()
            .Merge(placement.InventoryVersion.AsUnitObservable(), placement.IsPlacing.AsUnitObservable(), Localize.OnChanged)
            .Where(_ => isActiveAndEnabled)
            .Subscribe(_ => Refresh())
            .AddTo(this);
    }

    public override void Open()
    {
        mTabs.Mark((int)eFurniturePlaceGroup.FloorFurniture);
        base.Open();
    }

    protected override void Refresh()
    {
        RefreshSelected();

        var placement = GameInstance.Model.Placement;
        var selected = placement.Selected.Value;
        var items = placement.BuildPlacementCardData((eFurniturePlaceGroup)mTabs.Selected, eFurnitureCategory.All);
        mCells.Show(items, (cell, item) =>
        {
            bool isSelected = selected.IsValid && selected.Tid == item.Tid && selected.IsSub == item.IsSub && selected.ColorIndex == item.ColorIndex;
            cell.Set(placement.GetFurnitureIcon(item.Tid, item.IsSub, item.ColorIndex), null, () => placement.TryPlaceStored(item), isSelected);
            // 바닥과 벽지는 한 번 사면 몇 칸이든 붙일 수 있어 수를 세지 않는다.
            cell.SetCount(item.IsUnlimitedUnlocked ? string.Empty : item.StoredCount.ToString());
        });
        mEmptyList.SetActive(items.Count == 0);
    }

    private void OnSelectTab()
    {
        mScroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    private static void Retrieve()
    {
        if (GameInstance.Model.Placement.RetrieveSelected())
            GameInstance.Sound.PlayUI(eUISound.Close);
    }

    private void RefreshSelected()
    {
        var placement = GameInstance.Model.Placement;
        var selected = placement.Selected.Value;
        var data = selected.IsValid ? placement.GetFurnitureData(selected.Tid, selected.IsSub, selected.ColorIndex) : null;
        mSelectedRoot.SetActive(data != null);
        mEmptyRoot.SetActive(data == null);
        if (data == null)
            return;

        string color = placement.GetColorName(data.Tid, data.IsSub, data.ColorIndex);
        mIcon.Set(placement.GetFurnitureIcon(data.Tid, data.IsSub, data.ColorIndex));
        mTextName.SetTextEx(string.IsNullOrEmpty(color) ? data.Name : Localize.Format("Shop_FurnitureWithColor", data.Name, color));
        mRowSize.Set(Localize.Get("Placement_Size"), Localize.Format("Placement_SizeCells", data.Width, data.Height));
        // 오븐은 놓은 수와 놓을 수 있는 수(똘이에게서 늘린다)를 보여 준다.
        if (!data.IsSub && GameInstance.Table.Get<FurnitureRow>(data.Tid)?.FurnitureType == eFurnitureType.Oven)
            mRowOwned.Set(Localize.Get("Placement_OvenLabel"), Localize.Format("Common_CountOf", placement.GetPlacementIds(eFurnitureType.Oven).Count, GameInstance.Model.Oven.OvenMax.Value));
        else
            mRowOwned.Set(Localize.Get("Placement_OwnedLabel"), data.IsUnlimitedUnlocked ? Localize.Get("Placement_Owned") : Localize.Format("Common_Count", data.OwnedCount));
        mRowPlace.Set(Localize.Get("Placement_PlaceLabel"), PlacementModel.GetUsePlaceText(data.Tid, data.IsSub));
        mBtnRetrieve.Set(Localize.Get("Placement_Retrieve"), Retrieve, placement.GetRetrieveLockReason());
    }
}
