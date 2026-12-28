
using System;
using System.Collections.Generic;

using UnityEngine;
using UniRx;


public partial class GameModeLobby : GameModeBase
{
    private enum eGameModeLobbyState
    {
        // 저장 칸을 고른다. 저장이 하나도 없는 첫 실행이면 고르지 않고 1번 칸에서 바로 새 게임을 시작한다.
        SelectSave,

        // 새 게임이면 나고 프롤로그를 먼저 튼다. 볼 필요가 없으면 바로 Init으로 간다.
        Prologue,

        Init,

        //준비가 필요한 상태들 - 순차 실행
        OpenLobbyUI,
        WaitWaypointGroup,

        //TODO: 매장 준비
        
        // 매장 시작
        Spawn,
    }

    [SerializeField] private GameObject[] mNpcPrefabs;

    [SerializeField] private GameObject mLobbyCharUIPrefab;

    private readonly StateMachine<eGameModeLobbyState> mStateMachine = new StateMachine<eGameModeLobbyState>();

    private IDisposable mWaypointGroupDisposable;

    public override void Init()
    {
        base.Init();

        RegisterStates();
    }
}
