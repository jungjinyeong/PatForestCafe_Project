using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UniRx;
using Unity.VisualScripting;

public partial class GameInstance : MonoBehaviour
{
    private const int TARGET_FRAME_RATE = 60;

    private bool mIsRestarting;

    void Awake()
    {
        mInstance = this;
        DontDestroyOnLoad(this);

        Init();
    }

    public void Init()
    {
        LimitFrameRate();

        mResourceMgr = this.GetOrAddComponent<ResourceMgr>();
        mResourceMgr.Init();

        mTableMgr = new TableManager();
        mTableMgr.LoadAllTables();

        // 테이블 Row의 <string> 컬럼과 UITextEx가 쓰는 텍스트. UI보다 먼저 로드한다.
        Localize.Load();

        if (UI == null && FindFirstObjectByType<UIManager>() == null)
        {
            GameObject uiMgr = Resources.Load("UIManager") as GameObject;
            if(uiMgr != null)
            {
                var create = GameObject.Instantiate(uiMgr);
                create.transform.position = Vector3.zero;
                create.transform.rotation = Quaternion.identity;
                create.transform.localScale = Vector3.one;
            }
        }

        // 씬에 이미 있는 UIManager가 아직 Awake 전이면(Awake 순서 미보장) 지금 초기화한다 — 아래 SceneManager.Init이 UI를 연다.
        if (UI == null)
        {
            var sceneUIManager = FindFirstObjectByType<UIManager>();
            if (sceneUIManager != null)
                sceneUIManager.EnsureInstance();
        }

        mSoundMgr = this.GetOrAddComponent<SoundManager>();
        mSoundMgr.Init();

        mInputMgr = this.GetOrAddComponent<InputManager>();
        mInputMgr.Init();

        mWayPointMgr = this.GetOrAddComponent<WayPointManager>();
        mWayPointMgr.Init();

        mPoolMgr = this.GetOrAddComponent<ObjectPoolManager>();
        mPoolMgr.Init();

        mSpawnMgr = this.GetOrAddComponent<SpawnManager>();

        mCommonModelMgr = this.GetOrAddComponent<CommonModelManager>();
        mCommonModelMgr.Init();

        // 저장에 누적 실행 시간과 게임 시각이 들어 있어 시간 관리자가 먼저 준비돼야 한다.
        mTimeMgr = this.GetOrAddComponent<TimeManager>();
        mTimeMgr.Init();

        // 이 둘은 저장 칸을 고른 뒤 BeginGame에서 시작한다.
        mSaveMgr = this.GetOrAddComponent<SaveManager>();
        mSimulationMgr = this.GetOrAddComponent<SimulationManager>();

        mDayNightMgr = this.GetOrAddComponent<DayNightManager>();
        mDayNightMgr.Init();

        // 순서 중요: SceneManager는 다른 매니저들이 초기화된 후에 초기화되어야 함
        mSceneMgr = new SceneManager();
        mSceneMgr.Init();
    }

    // 저장 칸을 불러오고 게임 시간을 돌리기 시작한다. 어느 칸인지는 게임 모드가 정한다. newName은 빈 칸에서 새로 시작할 때만 쓴다.
    public void BeginGame(int slot, string newName = null)
    {
        mSaveMgr.Begin(slot, newName);
        mSimulationMgr.Init();
    }

    // 켜 두는 게임이라 제한이 없으면 GPU가 쉬지 않고 돈다.
    // VSync가 켜져 있으면 이 값이 무시되므로 QualitySettings의 VSync는 꺼 둔다.
    private static void LimitFrameRate() => Application.targetFrameRate = TARGET_FRAME_RATE;

    public void Clear()
    {
        mSoundMgr?.Clear();
        mCommonModelMgr?.Clear();
        mSaveMgr?.StopAutoSave();
        UI?.Clear();
    }

    public void Reset()
    {
        mSoundMgr?.Destory();
    }

    // 게임을 처음부터 다시 시작한다(언어 변경 등). 저장 → 씬을 넘어 남는 GameInstance·UIManager를 지우고 →
    // 지금 씬을 다시 불러온다. 다시 불린 씬의 GameInstance가 Awake에서 Init부터 다시 한다(저장 데이터도 다시 로드).
    public void Restart()
    {
        if (mIsRestarting)
            return;

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string scenePath = scene.path;
        int buildIndex = scene.buildIndex;

#if !UNITY_EDITOR
        // 빌드 설정에 없는 씬은 다시 불러올 수 없다. 저장·시뮬레이션을 멈추고 GameInstance·UIManager를 지우기 전에 막아야 게임이 멈추지 않는다.
        if (buildIndex < 0)
        {
            Logger.Error($"[GameInstance] 빌드 설정에 없는 씬({scene.name})이라 재시작할 수 없습니다. 바뀐 설정은 다음 실행부터 적용됩니다.");
            return;
        }
#endif

        mIsRestarting = true;

        // Clear()는 부르지 않는다: 모델을 먼저 비우면 씬이 바뀌기 전 프레임에 옛 씬 객체(배치 입력 등)가
        // 모델을 읽다가 오류가 난다. 모델·UI는 GameInstance·UIManager와 함께 사라지고 새 Init이 다시 만든다.
        mSaveMgr?.Save();
        mSaveMgr?.StopAutoSave();
        mSimulationMgr?.Clear();

        if (UI != null)
            Destroy(UI.gameObject);
        Destroy(gameObject);

#if UNITY_EDITOR
        // 에디터는 빌드 설정에 없는 씬(MainLobby 등)도 다시 불러올 수 있도록 경로로 로드한다.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scenePath,
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
        UnityEngine.SceneManagement.SceneManager.LoadScene(buildIndex);
#endif
    }
}