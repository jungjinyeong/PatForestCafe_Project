using System;
using UnityEngine;
using TMPro;
using UniRx;
using Extension;
using UnityEngine.Serialization;

// 가공섬: 지도 위 시설(목장·유제품 공방·농장·커피 농장·양봉장)을 눌러 재료를 얻는다.
// 지도는 계절별 섬 프리팹(Season.csv IslandPrefab)을 월드에 띄운 것(IngredientIslandWorld). 이 창은 그 위의 버튼·결과 텍스트만 그린다.
// 상점·디저트 제작(오븐)·재배형 공방은 로비에서 다룬다.
public class UIRootIngredientIsland : UIWndBase
{
    public struct Param { }

    private const float GATHER_RESULT_SHOW_SECONDS = 1.5f;

    [Header("Gather Result")]
    [Tooltip("(선택) 시설을 눌러 얻은 재료를 잠깐 보여 주는 텍스트")]
    [SerializeField] private TextMeshProUGUI mTextGatherResult;
    [Tooltip("(선택) 결과 텍스트와 배경을 함께 켜고 끄는 묶음. 비우면 텍스트만 켜고 끈다.")]
    [SerializeField] private GameObject mGatherResultRoot;

    [Header("Buttons")]
    [SerializeField, FormerlySerializedAs("mBtnOpenBreadMinigame")] private UIButtonEx mBtnOpenDessertMinigame;
    [Tooltip("화면 위쪽 [로비로]. 로비 오른쪽 패널 [가공섬] 탭으로 들어온 뒤 돌아가는 유일한 경로.")]
    [SerializeField] private UIButtonEx mBtnBackToLobby;

    private readonly SerialDisposable mGatherResultTimer = new SerialDisposable();
    private IngredientIslandWorld mWorld;

    private GameObject GatherResultObject => mGatherResultRoot != null ? mGatherResultRoot : mTextGatherResult.gameObject;

    public override eUIType GetUIType() => eUIType.RootIngredientIsland;

    // 메뉴 레이어라 다른 루트(로비)를 열면 비활성화된다(UIWndBase.Close는 virtual이 아님). 그때 섬 월드도 숨기고 로비 카메라를 돌려준다.
    private void OnDisable()
    {
        if (mWorld != null)
            mWorld.Hide();
    }

    // 섬 월드는 씬에 생기고 이 창(UIManager, DontDestroyOnLoad)과 수명이 달라서 창이 없어질 때 같이 지운다.
    // 씬이 바뀌어 월드만 사라진 경우는 다음 Open에서 다시 만든다.
    private void OnDestroy()
    {
        if (mWorld != null)
            Destroy(mWorld.gameObject);
        mWorld = null;
    }

    public override void Init()
    {
        base.Init();

        mGatherResultTimer.AddTo(this);

        if (mBtnOpenDessertMinigame != null) mBtnOpenDessertMinigame.OnSubscribeOnClick(OnClickOpenDessertMinigame).AddTo(this);
        if (mBtnBackToLobby != null) mBtnBackToLobby.OnSubscribeOnClick(OnClickBackToLobby).AddTo(this);
    }

    public override void Open()
    {
        base.Open();

        HideGatherResult();

        if (mWorld == null)
            mWorld = IngredientIslandWorld.Create(OnClickWorldFacility);
        mWorld.Show();
    }

    public override void Destroy()
    {
        base.Destroy();
    }

    private void OnClickWorldFacility(IslandFacilityObject facility)
    {
        // 레시피 연구소는 로비 특별층 레시피 연구대(Intaraction_RecipeLab)로 옮겨 가 섬의 건물은 그림만 남긴다(누르는 기능 꺼짐).
        if (facility.IsRecipeLab)
            return;

        // 가공형 시설(IngredientFacility.csv MachineTids가 있는 것)은 로비 특별층 가공 기계로 옮겨 가 섬 건물은 그림만 남긴다.
        if (Intaraction_ProcessingMachine.IsMovedToSpecialFloor(facility.FacilityTid))
            return;

        if (facility.FacilityTid != 0)
            OnClickFacility(facility.FacilityTid);
    }

    // 임시 규칙: 누를 때마다 시설 생산 재료 중 하나를 1개 얻는다(상세 생산 방식은 기획 확정 전).
    private void OnClickFacility(int facilityTid)
    {
        int gainedTid = GameInstance.Model.Ingredient.GatherFromFacility(facilityTid);
        if (gainedTid == 0)
            return;

        var facility = GameInstance.Table.Get<CTable.IngredientFacilityRow>(facilityTid);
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

    // 레시피 연구소는 섬의 RecipeLab 건물로 연다(화면 버튼은 2026-12-15 제거).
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
