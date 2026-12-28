using System.Collections.Generic;

using UnityEngine;
using UniRx;

public partial class GameModeLobby
{
    void RegisterStates()
    {
        mStateMachine.RegisterState(eGameModeLobbyState.SelectSave, OnEnterSelectSave);
        mStateMachine.RegisterState(eGameModeLobbyState.Prologue, OnEnterPrologue);
        mStateMachine.RegisterState(eGameModeLobbyState.Init, OnEnterInit);
        mStateMachine.RegisterState(eGameModeLobbyState.OpenLobbyUI, OnEnterOpenLobbyUI);
        mStateMachine.RegisterState(eGameModeLobbyState.WaitWaypointGroup, OnEnterWaitWaypointGroup, OnExitWaitWaypointGroup);
        mStateMachine.RegisterState(eGameModeLobbyState.Spawn, OnEnterSpawn);

        mStateMachine.ChangeState(eGameModeLobbyState.SelectSave);
    }

    private void OnEnterSelectSave()
    {
        // 언어를 바꿔 다시 시작했으면 하던 칸을 그대로 잇는다.
        if (SaveManager.CurrentSlot > 0)
        {
            BeginGame(SaveManager.CurrentSlot, null);
            return;
        }
        if (!SaveSlotFile.HasAny())
        {
            BeginGame(1, null);
            return;
        }

        // HUD와 월드 입력은 게임을 불러온 뒤에만 쓸 수 있다.
        SetPlayInputEnabled(false);
        GameInstance.UI.Open<UIRootSaveSelect, UIRootSaveSelect.Param>(eUIType.RootSaveSelect, new UIRootSaveSelect.Param { OnSelect = OnSelectSave });
    }

    private void OnSelectSave(int slot, string newName)
    {
        var transition = GameInstance.UI.Transition;
        if (transition != null)
            transition.Play(() => LeaveSelectSave(slot, newName));
        else
            LeaveSelectSave(slot, newName);
    }

    private void LeaveSelectSave(int slot, string newName)
    {
        GameInstance.UI.Close(eUIType.RootSaveSelect);
        SetPlayInputEnabled(true);
        BeginGame(slot, newName);
    }

    private void BeginGame(int slot, string newName)
    {
        GameInstance.Instance.BeginGame(slot, newName);
        mStateMachine.ChangeState(eGameModeLobbyState.Prologue);
    }

    private static void SetPlayInputEnabled(bool isEnabled)
    {
        GameInstance.Input.enabled = isEnabled;
        GameInstance.UI.HudController.gameObject.SetActive(isEnabled);
    }

    private void OnEnterPrologue()
    {
        if (!GameInstance.Save.IsProloguePending || !PrologueDirector.TryPlay(OnPrologueFinished))
            mStateMachine.ChangeState(eGameModeLobbyState.Init);
    }

    // 화면이 덮인 동안 불린다. 프롤로그가 바꾼 카메라·시간·입력은 이미 원래대로 돌아와 있다.
    private void OnPrologueFinished()
    {
        GameInstance.Save.CompletePrologue();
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
