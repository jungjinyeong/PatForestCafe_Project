using UniRx;
using UnityEngine;
using TMPro;
using Extension;

// 배치 화면 위쪽 버튼 줄(프리팹 UI_PlacementActionBar, UI_HudController 탑바 줄). 배치 모드일 때만 보인다.
// [배치 모드] 표시 + [되돌리기] [배치 초기화] [배치 완료] + "배치 n / m"(보고 있는 층 기준, Floor.csv MaxPlacement).
// 배치 모드 동안은 같은 줄의 영업 상태 버튼·카페 레벨을 숨긴다(mHideWhileEditing).
// UIHudController.Init()에서 Init()을 호출한다.
public class UIPlacementActionBar : MonoBehaviour
{
    [SerializeField] private GameObject mRoot;
    [SerializeField] private UIButtonEx mBtnUndo;
    [SerializeField] private UIButtonEx mBtnReset;
    [SerializeField] private UIButtonEx mBtnDone;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [Tooltip("배치 모드 동안 숨길 탑바 요소(영업 상태 버튼, 카페 레벨 등)")]
    [SerializeField] private GameObject[] mHideWhileEditing;

    private bool mIsInitialized;

    public void Init()
    {
        if (mIsInitialized) return;
        mIsInitialized = true;

        var placement = GameInstance.Model.Placement;

        mBtnUndo.OnSubscribeOnClick(placement.Undo).AddTo(this);
        mBtnReset.OnSubscribeOnClick(OnClickReset).AddTo(this);
        mBtnDone.OnSubscribeOnClick(() => placement.SetEditMode(false)).AddTo(this);

        placement.IsEditMode
            .Subscribe(OnEditModeChanged)
            .AddTo(this);

        placement.IsUndoAvailable
            .Subscribe(isAvailable => mBtnUndo.interactable = isAvailable)
            .AddTo(this);

        placement.InventoryVersion.AsUnitObservable()
            .Merge(placement.PlacedLayoutChanged)
            .Merge(GameInstance.Model.Floor.ViewingFloor.AsUnitObservable())
            .Where(_ => placement.IsEditMode.Value)
            .Subscribe(_ => RefreshCount())
            .AddTo(this);
    }

    private void OnEditModeChanged(bool isEditMode)
    {
        mRoot.SetActive(isEditMode);
        if (mHideWhileEditing != null)
        {
            foreach (var go in mHideWhileEditing)
            {
                if (go != null)
                    go.SetActive(!isEditMode);
            }
        }

        if (isEditMode)
            RefreshCount();
    }

    private void RefreshCount()
    {
        if (mTextCount == null)
            return;

        var placement = GameInstance.Model.Placement;
        int floor = GameInstance.Model.Floor.ViewingFloor.Value;
        int count = placement.GetPlacedCountOnFloor(floor);
        int max = placement.GetMaxPlacement(floor);
        mTextCount.SetTextEx(max > 0 ? Localize.Format("Placement_Count", count, max) : Localize.Format("Placement_CountNoMax", count));
    }

    private void OnClickReset()
    {
        GameInstance.UI.Open<UIPopupConfirm, UIPopupConfirm.Param>(eUIType.PopupConfirm, new UIPopupConfirm.Param
        {
            Title = Localize.Get("Placement_Reset"),
            Message = Localize.Get("Placement_ResetMessage"),
            OkText = Localize.Get("Placement_ResetOk"),
            OnOk = () => GameInstance.Model.Placement.ResetAllPlacedFurniture(),
        });
    }
}
