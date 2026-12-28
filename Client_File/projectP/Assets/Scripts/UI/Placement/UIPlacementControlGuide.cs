using System.Text;
using TMPro;
using UniRx;
using UnityEngine;

// 건축(배치) 모드 조작 안내(프리팹 UI_PlacementControlGuide, UI_HudController 안에 배치). UIHudController.Init()에서 Init을 호출한다.
// 배치 모드(PlacementModel.IsEditMode)일 때만 보이고, 들고 있는지(IsPlacing)에 따라 안내 줄이 바뀐다.
// 키 이름은 PlacementInputController의 실제 바인딩에서 읽으므로 키를 바꾸면 안내도 같이 바뀐다.
public class UIPlacementControlGuide : MonoBehaviour
{
    [SerializeField] private GameObject mRoot;
    [SerializeField] private TextMeshProUGUI mTextGuide;
    [Tooltip("한 줄로 이어 쓴다. 끄면 항목마다 줄을 바꾼다.")]
    [SerializeField] private bool mSingleLine;
    [Tooltip("배치 모드 동안은 숨긴다(배치 모드 안내는 가구 패널이 맡고, 이 안내는 상점에서 산 가구를 들고 있을 때만 보인다).")]
    [SerializeField] private bool mHideInEditMode;

    private readonly StringBuilder mBuilder = new StringBuilder();
    private readonly SerialDisposable mBindingsChangedSubscription = new SerialDisposable();
    private bool mIsInitialized;

    public void Init()
    {
        if (mIsInitialized)
            return;
        mIsInitialized = true;

        mBindingsChangedSubscription.AddTo(this);

        var placement = GameInstance.Model.Placement;

        placement.IsEditMode
            .CombineLatest(placement.IsPlacing, placement.IsDemolishMode, PlacementInputController.Current,
                (isEditMode, isPlacing, isDemolishMode, controller) => isEditMode)
            .Subscribe(_ => Refresh())
            .AddTo(this);

        // 컨트롤러가 바뀌면(로비 재진입 등) 그 컨트롤러의 바인딩 변경을 다시 구독한다.
        PlacementInputController.Current
            .Subscribe(controller => mBindingsChangedSubscription.Disposable = controller != null
                ? controller.BindingsChanged.Subscribe(_ => Refresh())
                : null)
            .AddTo(this);
    }

    private void Refresh()
    {
        // 종료/씬 정리 중에 컨트롤러가 파괴되며 Current=null을 알릴 때 이미 모델이나 이 오브젝트가 정리됐을 수 있다.
        if (this == null || GameInstance.Model == null || GameInstance.Model.Placement == null)
            return;

        var placement = GameInstance.Model.Placement;
        var controller = PlacementInputController.Current.Value;

        // 상점에서 산 직후처럼 배치 모드 밖에서 들고 있기에 들어간 경우에도 조작법을 보여 준다.
        bool isVisible = (placement.IsEditMode.Value || placement.IsPlacing.Value) && controller != null
            && !(mHideInEditMode && placement.IsEditMode.Value);
        if (mRoot != null)
            mRoot.SetActive(isVisible);

        if (!isVisible || mTextGuide == null)
            return;

        mBuilder.Clear();

        if (placement.IsDemolishMode.Value)
        {
            mBuilder.Append($"<color=#FF7A7A><b>{Localize.Get("Placement_GuideDemolishMode")}</b></color>").Append(Separator);
            AppendLine(controller, PlacementInputController.ACTION_PLACE, Localize.Get("Placement_GuideDemolish"));
            AppendKeyLine($"{controller.GetKeyDisplayName(PlacementInputController.ACTION_DEMOLISH)} / {controller.GetKeyDisplayName(PlacementInputController.ACTION_CANCEL)}",
                Localize.Get("Placement_GuideDemolishOff"));
        }
        else if (placement.IsBulkPlacing)
        {
            string placeKey = controller.GetKeyDisplayName(PlacementInputController.ACTION_PLACE);
            AppendLine(controller, PlacementInputController.ACTION_PLACE, Localize.Get("Placement_GuidePlaceDrag"));
            AppendKeyLine($"{controller.GetKeyDisplayName(PlacementInputController.ACTION_FILL_MODIFIER)} + {placeKey}", Localize.Get("Placement_GuideFill"));
            if (placement.CanRotatePlacing)
                AppendLine(controller, PlacementInputController.ACTION_ROTATE, Localize.Get("Placement_GuideRotate"));
            AppendLine(controller, PlacementInputController.ACTION_CANCEL, Localize.Get("Placement_GuideStop"));
        }
        else if (placement.IsPlacing.Value)
        {
            AppendLine(controller, PlacementInputController.ACTION_PLACE, Localize.Get("Placement_GuidePlace"));
            if (placement.CanRotatePlacing)
                AppendLine(controller, PlacementInputController.ACTION_ROTATE,
                    Localize.Get(placement.PlacingOrientMode == CTable.eFurnitureOrientMode.FlipXOnly ? "Placement_GuideFlip" : "Placement_GuideRotate"));
            AppendLine(controller, PlacementInputController.ACTION_CANCEL, Localize.Get("Common_Cancel"));
        }
        else
        {
            AppendLine(controller, PlacementInputController.ACTION_PLACE, Localize.Get("Placement_GuidePickUp"));
            AppendLine(controller, PlacementInputController.ACTION_PLACE, Localize.Get("Placement_GuidePan"));
            AppendLine(controller, PlacementInputController.ACTION_DEMOLISH, Localize.Get("Placement_GuideDemolishMode"));
            AppendLine(controller, PlacementInputController.ACTION_TOGGLE_GRID, Localize.Get("Placement_GuideGrid"));
        }

        mTextGuide.text = mBuilder.ToString().TrimEnd().TrimEnd('·').TrimEnd();
    }

    private string Separator => mSingleLine ? "  ·  " : "\n";

    private void AppendLine(PlacementInputController controller, string actionName, string description)
    {
        AppendKeyLine(controller.GetKeyDisplayName(actionName), description);
    }

    private void AppendKeyLine(string key, string description)
    {
        if (string.IsNullOrEmpty(key))
            return;

        mBuilder.Append("<b>").Append(key).Append("</b>  ").Append(description).Append(Separator);
    }
}
