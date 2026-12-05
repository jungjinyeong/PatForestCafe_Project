using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension;

// 로비 오른쪽 패널의 가구 배치 화면(UI_Root_Lobby/Sidebar/TabArea/ContentSlot/PlacementView). 오른쪽 세로 탭 [가구 배치]가 켠다.
// 이 화면이 보이는 동안이 배치 모드(PlacementModel.IsEditMode)다 — 켜고 끄는 건 UILobbySidePanel이 맡는다.
// 배치 화면 개편(12-06): 가구 목록은 아래 트레이(UIPlacementTray), 버튼 줄은 위(UIPlacementActionBar)로 옮겼고,
// 여기는 [창고 1][창고 2][+](모양만, 준비 중) + '선택 가구'(그림·이름·크기·사용 장소·보유) + [회수] [보관함]이다.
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
    [SerializeField] private TextMeshProUGUI mTextSize;
    [SerializeField] private TextMeshProUGUI mTextPlace;
    [SerializeField] private TextMeshProUGUI mTextOwned;

    [Header("Buttons")]
    [SerializeField] private UIButtonEx mBtnRetrieve;
    [SerializeField] private UIButtonEx mBtnStorage;
    [Tooltip("보관함 보기가 켜져 있을 때 표시(선택)")]
    [SerializeField] private GameObject mStorageOnMark;
    [Tooltip("아래 트레이 — [보관함]이 보관 중인 가구만 보기를 켜고 끈다")]
    [SerializeField] private UIPlacementTray mTray;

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
            mBtnStorage.OnSubscribeOnClick(OnClickStorage).AddTo(this);

        placement.Selected.AsUnitObservable()
            .Merge(placement.InventoryVersion.AsUnitObservable())
            .Merge(placement.IsPlacing.AsUnitObservable())
            .Subscribe(_ => RefreshSelected())
            .AddTo(this);

        if (mTray != null && mStorageOnMark != null)
        {
            mTray.IsStoredOnly
                .Subscribe(isOn => mStorageOnMark.SetActive(isOn))
                .AddTo(this);
        }
    }

    private void RefreshSelected()
    {
        var selected = GameInstance.Model.Placement.Selected.Value;
        var data = selected.IsValid ? GameInstance.Model.Placement.GetFurnitureData(selected.Tid, selected.IsSub) : null;

        if (mSelectedRoot != null)
            mSelectedRoot.SetActive(data != null);
        if (mEmptyRoot != null)
            mEmptyRoot.SetActive(data == null);
        if (mBtnRetrieve != null)
            mBtnRetrieve.interactable = data != null;

        if (data == null)
            return;

        var icon = GameInstance.Model.Placement.GetFurnitureIcon(data.Tid, data.IsSub);
        mIcon.sprite = icon;
        mIcon.preserveAspect = true;
        mIcon.enabled = icon != null;

        mTextName.SetTextEx(data.Name);
        mTextSize.SetTextEx($"{data.Width}×{data.Height}칸");
        mTextPlace.SetTextEx(PlacementModel.GetUsePlaceText(data.Tid, data.IsSub));
        mTextOwned.SetTextEx(data.IsUnlimitedUnlocked ? "보유" : $"{data.OwnedCount}개");
    }

    private void OnClickStorage()
    {
        if (mTray != null)
            mTray.SetStoredOnly(!mTray.IsStoredOnly.Value);
    }

    private static void OpenStorageComingSoon()
    {
        GameInstance.UI.Open<UIPopupComingSoon, UIPopupComingSoon.Param>(eUIType.PopupComingSoon,
            new UIPopupComingSoon.Param { Message = "창고 확장은 준비 중이에요" });
    }
}
