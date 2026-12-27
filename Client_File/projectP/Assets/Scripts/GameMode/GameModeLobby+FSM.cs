using System.Collections.Generic;

using UnityEngine;
using UniRx;

public partial class GameModeLobby
{
    void RegisterStates()
    {
        mStateMachine.RegisterState(eGameModeLobbyState.Init, OnEnterInit);
        mStateMachine.RegisterState(eGameModeLobbyState.OpenLobbyUI, OnEnterOpenLobbyUI);
        mStateMachine.RegisterState(eGameModeLobbyState.WaitWaypointGroup, OnEnterWaitWaypointGroup, OnExitWaitWaypointGroup);
        mStateMachine.RegisterState(eGameModeLobbyState.Spawn, OnEnterSpawn);

        mStateMachine.ChangeState(eGameModeLobbyState.Init);
    }

    private void OnEnterInit()
    {
        // 씬에 놓인 것 중 게임 데이터가 있어야 시작하는 것들.
        foreach (var postProcess in FindObjectsByType<LobbyPostProcessController>(FindObjectsSortMode.None))
            postProcess.Init();
        foreach (var place in FindObjectsByType<FarmPlaceView>(FindObjectsSortMode.None))
            place.Init();
        foreach (var village in FindObjectsByType<VillagePlaceView>(FindObjectsSortMode.None))
            village.Init();

        mStateMachine.ChangeState(eGameModeLobbyState.OpenLobbyUI);
    }

    private void OnEnterOpenLobbyUI()
    {
        GameInstance.UI.Open<UIRootLobby, UIRootLobby.Param>(eUIType.RootLobby, new UIRootLobby.Param());
        GameInstance.UI.HudController.Init();

        mStateMachine.ChangeState(eGameModeLobbyState.WaitWaypointGroup);
    }

    private void OnEnterWaitWaypointGroup()
    {
        mWaypointGroupDisposable = MessageBroker.Default.Receive<CEvent.WaypointGroupRegist>()
            .Subscribe(e => CheckWaypointGroupsReady(e.waypointGroups))
            .AddTo(this);
        // 로비 UI가 열리면서 이미 등록됐으면 바로 넘어간다.
        CheckWaypointGroupsReady(GameInstance.WayPoint.WaypointGroups);
    }

    private void OnExitWaitWaypointGroup()
    {
        mWaypointGroupDisposable?.Dispose();
        mWaypointGroupDisposable = null;
    }

    private void CheckWaypointGroupsReady(IReadOnlyList<WaypointGroup> waypointGroups)
    {
        if (waypointGroups == null || waypointGroups.Count <= 0)
            return;

        GameInstance.Spawn.SetInfo(mLobbyCharUIPrefab, mNpcPrefabs);

        mStateMachine.ChangeState(eGameModeLobbyState.Spawn);
    }

    private void OnEnterSpawn()
    {
        BindBusiness();
    }
}
