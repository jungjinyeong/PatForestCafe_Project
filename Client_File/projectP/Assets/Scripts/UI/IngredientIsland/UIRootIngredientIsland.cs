using System;
using UnityEngine;
using TMPro;
using UniRx;
using Extension;
using UnityEngine.Serialization;

// 가공섬: 지도 위 시설(목장·유제품 공방·농장·차 재배·커피 농장·양봉장)을 눌러 재료를 얻는다.
// 상점·디저트 제작(오븐)·재배형 공방은 로비에서 다룬다.
public class UIRootIngredientIsland : UIWndBase
{
    public struct Param { }

    private const float GATHER_RESULT_SHOW_SECONDS = 1.5f;

    [Header("Facilities")]
    [Tooltip("지도 위 시설들. 각 시설 오브젝트의 UIIngredientFacilityView에 IngredientFacility.csv Tid를 지정한다.")]
    [SerializeField] private UIIngredientFacilityView[] mFacilityViews;
    [Tooltip("(선택) 시설을 눌러 얻은 재료를 잠깐 보여 주는 텍스트")]
    [SerializeField] private TextMeshProUGUI mTextGatherResult;
    [Tooltip("(선택) 결과 텍스트와 배경을 함께 켜고 끄는 묶음. 비우면 텍스트만 켜고 끈다.")]
    [SerializeField] private GameObject mGatherResultRoot;

    [Header("Buttons")]
    [SerializeField, FormerlySerializedAs("mBtnOpenBreadMinigame")] private UIButtonEx mBtnOpenDessertMinigame;
    [SerializeField] private UIButtonEx mBtnOpenRecipeLab;
    [Tooltip("화면 위쪽 [로비로]. 로비 오른쪽 패널 [가공섬] 탭으로 들어온 뒤 돌아가는 유일한 경로.")]
    [SerializeField] private UIButtonEx mBtnBackToLobby;

    private readonly SerialDisposable mGatherResultTimer = new SerialDisposable();

    private GameObject GatherResultObject => mGatherResultRoot != null ? mGatherResultRoot : mTextGatherResult.gameObject;

    public override eUIType GetUIType() => eUIType.RootIngredientIsland;

    public override void Init()
    {
        base.Init();

        mGatherResultTimer.AddTo(this);

        if (mFacilityViews != null)
            foreach (var view in mFacilityViews)
                if (view != null)
                    view.Init(OnClickFacility);

        if (mBtnOpenDessertMinigame != null) mBtnOpenDessertMinigame.OnSubscribeOnClick(OnClickOpenDessertMinigame).AddTo(this);
        if (mBtnOpenRecipeLab != null) mBtnOpenRecipeLab.OnSubscribeOnClick(OnClickOpenRecipeLab).AddTo(this);
        if (mBtnBackToLobby != null) mBtnBackToLobby.OnSubscribeOnClick(OnClickBackToLobby).AddTo(this);
    }

    public override void Open()
    {
        base.Open();

        HideGatherResult();
    }

    public override void Destroy()
    {
        base.Destroy();
    }

    // 임시 규칙: 누를 때마다 시설 생산 재료 중 하나를 1개 얻는다(상세 생산 방식은 기획 확정 전).
    private void OnClickFacility(UIIngredientFacilityView view)
    {
        int gainedTid = GameInstance.Model.Ingredient.GatherFromFacility(view.FacilityTid);
        if (gainedTid == 0)
            return;

        var facility = GameInstance.Table.Get<CTable.IngredientFacilityRow>(view.FacilityTid);
        var ingredient = GameInstance.Model.Ingredient.Get(gainedTid);
        string message = Localize.Format("Island_Gathered", facility?.Name, ingredient?.Name, ingredient?.Count.Value ?? 0);
        Logger.Log($"[UIRootIngredientIsland] {message}");
        ShowGatherResult(message);
    }

    // 메뉴 레이어 창이라 로비 루트를 열면 가공섬 화면은 닫힌다.
    private void OnClickBackToLobby()
    {
        GameInstance.UI.Open<UIRootLobby, UIRootLobby.Param>(eUIType.RootLobby, new UIRootLobby.Param());
    }

    private void OnClickOpenDessertMinigame()
    {
        GameInstance.UI.Open<UIPopupDessertMinigame, UIPopupDessertMinigame.Param>(eUIType.PopupDessertMinigame, new UIPopupDessertMinigame.Param());
    }

    private void OnClickOpenRecipeLab()
    {
        GameInstance.UI.Open<UIPopupRecipeLab, UIPopupRecipeLab.Param>(eUIType.PopupRecipeLab, new UIPopupRecipeLab.Param());
    }

    private void ShowGatherResult(string message)
    {
        if (mTextGatherResult == null)
            return;

        mTextGatherResult.SetTextEx(message);
        GatherResultObject.SetActive(true);
        mGatherResultTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(GATHER_RESULT_SHOW_SECONDS))
            .Subscribe(_ => HideGatherResult());
    }

    private void HideGatherResult()
    {
        mGatherResultTimer.Disposable = null;
        if (mTextGatherResult != null)
            GatherResultObject.SetActive(false);
    }
}
