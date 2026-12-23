using UniRx;
using UnityEngine;
using Extension;

public class UIRootLobby : UIWndBase
{
    public struct Param { }

    [SerializeField] private WaypointGroup[] mWaypointGroups;

    [Header("Floor")]
    [SerializeField] private LobbyFloorCameraController mFloorCamera;
    // 월드를 둘러싼 액자. 카메라가 월드 중심을 액자 안쪽 가운데에 맞춘다.
    [SerializeField] private LobbyViewFrame mViewFrame;

    // 오른쪽 열(세로 탭 + 창고 패널 + 층 이동 목록). 메뉴 버튼(창고/상점가/직원/배치/도감/업그레이드)은 모두 여기로 옮겼다(로비 UX 개편).
    [Header("Side Panel")]
    [SerializeField] private UILobbySidePanel mSidePanel;
    // 배치 화면 아래 가구 카드 트레이(배치 모드일 때만 보인다). 오른쪽 '선택 가구' 패널의 [보관함]이 참조한다.
    [SerializeField] private UIPlacementTray mPlacementTray;

    public override eUIType GetUIType() => eUIType.RootLobby;

    public override void Init()
    {
        base.Init();

        RegisterWaypointGroups();

        this.GetComponentsInChildren<UIDayNightBg>().Each(x => x.Init());
        this.GetComponentsInChildren<UILobbyNotice>(true).Each(x => x.Init());

        // 가구 구매 시 "지금 보고 있는 층"(FloorModel.ViewingFloor)을 알아야 하므로 가구 복원/배치보다 먼저 초기화한다.
        if (mFloorCamera != null)
        {
            mFloorCamera.SetViewFrame(mViewFrame);
            // 배치 화면 아래 트레이에 가린 층 아래쪽까지 위아래 이동으로 볼 수 있게 한다.
            if (mPlacementTray != null)
                mFloorCamera.SetBottomOccluder(() => mPlacementTray.CoveringRect);
            mFloorCamera.Init();
        }

        // 비네트 중심을 액자 안쪽에 맞추도록 액자를 넘긴다(LobbyPostProcessController는 씬 오브젝트).
        foreach (var postProcess in FindObjectsByType<LobbyPostProcessController>(FindObjectsSortMode.None))
            postProcess.SetViewFrame(mViewFrame);

        GameInstance.Model.Placement.RespawnSavedFurniture();
        ApplyFloorPresets();
        SubscribePlacementPopups();
        // 배치 모드 키 입력(R 회전, RMB 취소 등). 프리팹 편집 없이 런타임에 붙인다.
        if (GetComponent<PlacementInputController>() == null)
            gameObject.AddComponent<PlacementInputController>().Init();
        // G키 그리드 오버레이 표시(지금 보고 있는 층 영역에만). 층 영역이 모두 등록된 뒤라 여기서 초기화한다.
        if (GetComponent<PlacementGridOverlay>() == null)
            gameObject.AddComponent<PlacementGridOverlay>().Init();
        // 층 해금 연출 영상(지상층 / 지하층). 프리팹 편집 없이 런타임에 붙인다.
        if (GetComponent<UIFloorUnlockMovie>() == null)
            gameObject.AddComponent<UIFloorUnlockMovie>().Init();

        // 트레이가 배치 모드 구독을 먼저 걸어야 사이드 패널이 배치 모드를 켜고 끌 때 함께 열리고 닫힌다.
        if (mPlacementTray != null)
            mPlacementTray.Init();

        if (mSidePanel != null)
            mSidePanel.Init(mFloorCamera);
    }

    // 층 기본 배치(FloorPresetData): 열린 층 중 아직 깔지 않은 층(첫 실행이면 1F/T1)에 깔고, 이후 해금되는 층에도 깐다.
    // 층 영역이 등록되고 저장된 배치가 복원된 뒤라 여기서 한다.
    private void ApplyFloorPresets()
    {
        var placement = GameInstance.Model.Placement;
        var floor = GameInstance.Model.Floor;

        // 가구 크기 체계가 바뀐 구 세이브는 배치 기록이 비워져 왔으므로, 열린 층마다 기본 배치를 보관 재고로 다시 깐다(1회).
        if (placement.NeedsLayoutRebuild)
        {
            foreach (int unlocked in System.Linq.Enumerable.ToList(floor.UnlockedFloors))
                placement.RebuildPresetLayout(unlocked);
            placement.NeedsLayoutRebuild = false;
        }

        foreach (int unlocked in System.Linq.Enumerable.ToList(floor.UnlockedFloors))
            ApplyFloorDefaults(unlocked);

        floor.FloorUnlocked
            .Subscribe(ApplyFloorDefaults)
            .AddTo(this);
    }

    // 기본 배치를 처음 한 번 깔고, 그래도 빠진 필수 시설(계산대·키오스크·계단실·출입구)은 채운다(기존 세이브 포함).
    private static void ApplyFloorDefaults(int floor)
    {
        var placement = GameInstance.Model.Placement;
        placement.ApplyPresetIfFirstTime(floor);
        placement.EnsureRequiredFacilities(floor);
    }

    // 가구를 들고 있는 동안 → 확정/취소 팝업. 가구 목록은 오른쪽 패널의 [가구 배치] 화면(UISidePlacementView)이 맡는다.
    private void SubscribePlacementPopups()
    {
        var placement = GameInstance.Model.Placement;

        placement.IsPlacing
            .Subscribe(isPlacing => SetPopupOpen<UIPopupPlacementConfirm, UIPopupPlacementConfirm.Param>(eUIType.PopupPlacementConfirm, isPlacing))
            .AddTo(this);
    }

    private void SetPopupOpen<T, TParam>(eUIType uiType, bool open) where T : UIWndBase where TParam : struct
    {
        if (open)
            GameInstance.UI.Open<T, TParam>(uiType, default);
        else
            GameInstance.UI.Close(uiType);
    }

    // 오른쪽 패널의 내용 탭을 연다(상점가 "시설 업그레이드" → 업그레이드 탭 등).
    public void ShowSideTab(UILobbySidePanel.eSideTab tab)
    {
        if (mSidePanel != null)
            mSidePanel.ShowTab(tab);
    }

    public override void Open()
    {
        base.Open();
    }

    public override void Destroy()
    {
        base.Destroy();

    }

    private void RegisterWaypointGroups()
    {
        if (mWaypointGroups == null)
            return;

        foreach (var group in mWaypointGroups)
        {
            if (group == null) continue;

            group.Init();
            GameInstance.WayPoint.RegisterWaypointGroup(group);
        }
    }
}
