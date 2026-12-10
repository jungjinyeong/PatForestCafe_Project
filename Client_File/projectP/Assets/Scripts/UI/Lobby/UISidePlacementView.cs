using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension;

// 로비 오른쪽 패널의 가구 배치 화면(UI_Root_Lobby/Sidebar/TabArea/ContentSlot/PlacementView). 오른쪽 세로 탭 [가구 배치]가 켠다.
// 이 화면이 보이는 동안이 배치 모드(PlacementModel.IsEditMode)다 — 켜고 끄는 건 UILobbySidePanel이 맡는다.
// 배치 화면 개편(12-06): 가구 목록은 아래 트레이(UIPlacementTray), 버튼 줄은 위(UIPlacementActionBar)로 옮겼고,
// 여기는 [창고 1][창고 2][+](모양만, 준비 중) + '선택 가구'(그림·이름·색·크기·사용 장소·보유) + [회수]이다.
// 트레이가 항상 보관 중인 가구만 보이므로(구매는 상점가) 예전 [보관함] 토글은 없앴다.
// UILobbySidePanel.Init()에서 Init()을 호출한다.
public class UISidePlacementView : MonoBehaviour
{
    [Header("Storage Tabs (준비 중)")]
    [SerializeField] private UIButtonEx[] mStorageTabButtons;

    [Header("Selected Furniture")]
    [SerializeField] private GameObject mSelectedRoot;
    [Tooltip("선택한 가구가 없을 때 안내")]
    [SerializeField] private GameObject mEmptyRoot;
    [SerializeField] private Image mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [Tooltip("색 이름(선택). 색 목록이 없는 가구면 숨긴다.")]
    [SerializeField] private TextMeshProUGUI mTextColor;
    [SerializeField] private TextMeshProUGUI mTextSize;
    [SerializeField] private TextMeshProUGUI mTextPlace;
    [SerializeField] private TextMeshProUGUI mTextOwned;

    [Header("Buttons")]
    [SerializeField] private UIButtonEx mBtnRetrieve;
    [Tooltip("예전 [보관함] 토글 버튼. 트레이가 항상 보관품만 보여 쓰지 않으므로 숨긴다.")]
    [SerializeField] private UIButtonEx mBtnStorage;

    private bool mIsInitialized;

    public void Init()
    {
        if (mIsInitialized) return;
        mIsInitialized = true;

        if (mStorageTabButtons != null)
        {
            foreach (var button in mStorageTabButtons)
            {
                if (button != null)
                    button.OnSubscribeOnClick(OpenStorageComingSoon).AddTo(this);
            }
        }

        var placement = GameInstance.Model.Placement;
        if (mBtnRetrieve != null)
            mBtnRetrieve.OnSubscribeOnClick(() => placement.RetrieveSelected()).AddTo(this);
        if (mBtnStorage != null)
            mBtnStorage.gameObject.SetActive(false);

        placement.Selected.AsUnitObservable()
            .Merge(placement.InventoryVersion.AsUnitObservable())
            .Merge(placement.IsPlacing.AsUnitObservable())
            .Subscribe(_ => RefreshSelected())
            .AddTo(this);
    }

    private void RefreshSelected()
    {
        var selected = GameInstance.Model.Placement.Selected.Value;
        var data = selected.IsValid ? GameInstance.Model.Placement.GetFurnitureData(selected.Tid, selected.IsSub, selected.ColorIndex) : null;

        if (mSelectedRoot != null)
            mSelectedRoot.SetActive(data != null);
        if (mEmptyRoot != null)
            mEmptyRoot.SetActive(data == null);
        if (mBtnRetrieve != null)
            mBtnRetrieve.interactable = data != null;

        if (data == null)
            return;

        var icon = GameInstance.Model.Placement.GetFurnitureIcon(data.Tid, data.IsSub, data.ColorIndex);
        mIcon.sprite = icon;
        mIcon.preserveAspect = true;
        mIcon.enabled = icon != null;

        // 색 이름 칸이 따로 없으면 이름 뒤에 "(색)"으로 붙인다. 색 목록이 없는 가구는 이름만.
        string colorName = GameInstance.Model.Placement.GetColorName(data.Tid, data.IsSub, data.ColorIndex);
        bool hasColor = !string.IsNullOrEmpty(colorName);
        if (mTextColor != null)
        {
            mTextColor.gameObject.SetActive(hasColor);
            mTextColor.SetTextEx(colorName);
            mTextName.SetTextEx(data.Name);
        }
        else
            mTextName.SetTextEx(hasColor ? Localize.Format("Shop_FurnitureWithColor", data.Name, colorName) : data.Name);
        mTextSize.SetTextEx(Localize.Format("Placement_SizeCells", data.Width, data.Height));
        mTextPlace.SetTextEx(PlacementModel.GetUsePlaceText(data.Tid, data.IsSub));
        mTextOwned.SetTextEx(data.IsUnlimitedUnlocked ? Localize.Get("Placement_Owned") : Localize.Format("Common_CountPiece", data.OwnedCount));
    }

    private static void OpenStorageComingSoon()
    {
        GameInstance.UI.Open<UIPopupComingSoon, UIPopupComingSoon.Param>(eUIType.PopupComingSoon,
            new UIPopupComingSoon.Param { Message = Localize.Get("Placement_StorageComingSoon") });
    }
}
