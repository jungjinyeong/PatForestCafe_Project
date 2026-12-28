using System;
using System.Collections.Generic;
using CTable;
using UniRx;
using UnityEngine;

// 나고 프롤로그의 진행. 새 게임을 시작하면 로비를 열기 전에 GameModeLobby가 튼다.
// 바깥 장면 넷(+Street)과 카페 안 장면 둘(첫날 아침 +FirstMorning, 첫 손님 +FirstGuest)을 차례로 보여 주고, Esc를 누르면 건너뛴다.
// 장면을 시작할 때마다 번호를 저장해, 중간에 끄면 그 장면 처음부터 이어 한다.
// 도는 동안 게임 시간(밭·자동 저장)과 로비 입력을 멈추고, 화면이 덮인 동안 모두 되돌린 뒤 끝났음을 알린다.
public partial class PrologueDirector : MonoBehaviour
{
    // 값은 저장된다(SaveData.PrologueScene). 순서대로 튼다.
    private enum ePrologueScene
    {
        LastBus = 0,
        LitWindows = 1,
        FollowMe = 2,
        TreeNight = 3,
        FirstMorning = 4,
        FirstGuest = 5,
    }

    private const string RESOURCE_PATH = "Prologue/PrologueDirector";
    private const float PIXEL = 1f / 32f;
    // 밤거리를 놓는 곳. 로비 월드(가로 ±30, 세로 ±230칸)와 멀리 떨어져 있다.
    private static readonly Vector2 STREET_POSITION = new Vector2(1000f, -1000f);
    // 방 끝에서 바깥을 이만큼(칸) 더 보여 준다. 벽에 붙어 서도 나고 그림(좌우 1칸)이 잘리지 않는다.
    private const float ROOM_MARGIN = 1f;
    // 멈칫한 프레임에 한꺼번에 많이 걷지 않게 막는다.
    private const float MAX_STEP = 0.1f;
    // 걷는 빠르기(칸/초).
    private const float NAGO_SPEED = 88f * PIXEL;
    private const float NAGO_CARRY_SPEED = 66f * PIXEL;
    private const float MOUSE_SPEED = 58f * PIXEL;
    private const float MOUSE_CARRY_SPEED = 34f * PIXEL;
    private const float RABBIT_SPEED = 50f * PIXEL;

    [Header("Actors")]
    [SerializeField] private PrologueActor mNago;
    [SerializeField] private PrologueActor mMouse;
    [SerializeField] private PrologueActor mRabbit;

    [Header("Art")]
    [SerializeField] private Sprite[] mLeafSprites;
    [SerializeField] private Sprite mUnlitOvenSprite;
    [Tooltip("작은 불 4장, 중간 불 4장, 큰 불 4장.")]
    [SerializeField] private Sprite[] mFlameSprites;
    [SerializeField] private Sprite mGlowSprite;
    [SerializeField] private Sprite mButtonSprite;
    [SerializeField] private Sprite mSparkSprite;
    [SerializeField] private Sprite mDustSprite;

    private readonly PrologueInput mInput = new PrologueInput();
    // 진행 중인 장면. 끝내거나 건너뛰면 멈춘다.
    private readonly SerialDisposable mFlow = new SerialDisposable();
    // 장면을 넘기지 않고 옆에서 도는 연출(떠나는 버스, 어두워지는 거리).
    private readonly CompositeDisposable mSideFlow = new CompositeDisposable();
    private PrologueRoom mRoom;
    // 바깥 장면에서만 있다.
    private PrologueStreet mStreet;
    private PrologueCamera mCamera;
    private PrologueProps mProps;
    private PrologueFire mFire;
    private PrologueLeaves mLeaves;
    private PrologueSparks mSparks;
    private UIRootPrologue mUI;
    private Action mOnFinished;
    private float mOriginTimeScale;
    private bool mIsFinishing;
    private bool mIsRestored;

    // 틀 수 없으면(프리팹·1F·이야기에 쓰는 가구가 없음) 아무것도 바꾸지 않고 false.
    public static bool TryPlay(Action onFinished)
    {
        var prefab = GameInstance.Resource.ResourceLoad<PrologueDirector>(RESOURCE_PATH);
        var room = PrologueRoom.Create(GameInstance.Model.Floor.DefaultViewFloor);
        var street = GetSavedScene() < ePrologueScene.FirstMorning ? GameInstance.Resource.ResourceLoad<PrologueStreet>(PrologueStreet.RESOURCE_PATH) : null;
        bool isStreetReady = street != null || GetSavedScene() >= ePrologueScene.FirstMorning;
        if (prefab == null || room == null || !isStreetReady || Camera.main == null)
        {
            Logger.Error("[PrologueDirector] 프롤로그를 준비하지 못해 로비로 바로 갑니다.");
            return false;
        }

        var director = Instantiate(prefab);
        try
        {
            director.Begin(room, street, onFinished);
            return true;
        }
        catch (Exception exception)
        {
            // 가구 그림을 읽지 못하는 등 준비하다 깨지면, 멈춰 둔 시간과 입력을 되돌리고 로비로 보낸다.
            Logger.Error($"[PrologueDirector] 프롤로그를 준비하다 멈춰 로비로 바로 갑니다: {exception}");
            director.Restore();
            director.gameObject.SetActive(false);
            Destroy(director.gameObject);
            return false;
        }
    }

    // GameInstance.Awake 안에서 불리는 Begin에서 카메라를 움직이면 아직 Awake 전인 로비 카메라가 옮겨진 위치를 처음 위치로 잴 수 있어 Start에서 한다.
    private void Start()
    {
        mCamera = new PrologueCamera(Camera.main);
        mCamera.SetPostProcessing(mStreet == null);
        if (mStreet != null)
            mCamera.MoveTo(mStreet.Bounds, mNago.Position);
        else
            ShowRoom();
        Follow(0f);
        mFlow.Disposable = PlayFrom(GetSavedScene()).Subscribe(_ => Finish(), OnFlowError);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, MAX_STEP);
        if (!mIsFinishing)
        {
            // 건너뛸지 묻는 동안은 이야기도 멈춘다.
            if (GameInstance.UI.HasOpenPopup())
            {
                if (mInput.IsSkipPressed)
                    GameInstance.UI.CloseAllPopups();
                return;
            }
            // 화면이 덮였다 걷히는 동안에는 묻지 않는다.
            if (mInput.IsSkipPressed && !IsTransitionPlaying)
            {
                AskSkip();
                return;
            }
            UpdateControl(dt);
        }

        TickActor(mNago, dt);
        TickActor(mMouse, dt);
        TickActor(mRabbit, dt);
        mFire.Tick(dt);
        mSparks.Tick(dt);
        if (!mIsFinishing)
            mTicked.OnNext(dt);
    }

    private void LateUpdate()
    {
        if (!mIsRestored)
            Follow(GameInstance.UI.HasOpenPopup() ? 0f : Mathf.Min(Time.unscaledDeltaTime, MAX_STEP));
    }

    private void OnDestroy()
    {
        mFlow.Dispose();
        mSideFlow.Dispose();
        Restore();
    }

    // 모르는 번호면 처음부터 튼다.
    private static ePrologueScene GetSavedScene()
    {
        var scene = (ePrologueScene)GameInstance.Save.PrologueScene;
        return Enum.IsDefined(typeof(ePrologueScene), scene) ? scene : ePrologueScene.LastBus;
    }

    private IObservable<Unit> PlayFrom(ePrologueScene first)
    {
        var scenes = new List<IObservable<Unit>>();
        for (var scene = first; scene <= ePrologueScene.FirstGuest; scene++)
        {
            int number = (int)scene;
            scenes.Add(Do(() => GameInstance.Save.SetPrologueScene(number)));
            scenes.Add(PlayScene(scene, scene == first));
        }
        return Sequence(scenes.ToArray());
    }

    // isFirst = 여기서부터 시작하므로 앞 장면이 해 두었을 일까지 준비한다.
    private IObservable<Unit> PlayScene(ePrologueScene scene, bool isFirst)
    {
        switch (scene)
        {
            case ePrologueScene.LastBus: return PlayLastBus();
            case ePrologueScene.LitWindows: return PlayLitWindows(isFirst);
            case ePrologueScene.FollowMe: return PlayFollowMe(isFirst);
            case ePrologueScene.TreeNight: return PlayTreeNight(isFirst);
            case ePrologueScene.FirstMorning: return PlayFirstMorning();
            default: return PlayFirstGuest(isFirst);
        }
    }

    private void Begin(PrologueRoom room, PrologueStreet streetPrefab, Action onFinished)
    {
        mRoom = room;
        mOnFinished = onFinished;

        mOriginTimeScale = GameInstance.Time.TimeScale;
        GameInstance.Time.TimeScale = 0f;
        GameInstance.Input.Clear();
        GameInstance.Input.enabled = false;
        // HUD는 로비를 열 때 초기화되므로 그전에는 돌지 않게 통째로 꺼 둔다.
        GameInstance.UI.HudController.gameObject.SetActive(false);

        mProps = new PrologueProps(room, transform);
        mProps.Get(eFurnitureType.PickupTable).gameObject.SetActive(false);
        mFire = new PrologueFire(mProps.GetPicture(eFurnitureType.Oven), mUnlitOvenSprite, mFlameSprites, mGlowSprite);
        mSparks = new PrologueSparks(transform);
        if (streetPrefab != null)
        {
            mStreet = Instantiate(streetPrefab, STREET_POSITION, Quaternion.identity, transform);
            mStreet.Init();
            mNago.Init(mStreet, mStreet.Spot(PrologueStreet.STOP));
        }
        else
        {
            mNago.Init(room, room.StartPosition);
        }
        mMouse.gameObject.SetActive(false);
        mRabbit.gameObject.SetActive(false);
        mUI = GameInstance.UI.Open<UIRootPrologue, UIRootPrologue.Param>(eUIType.RootIntro, new UIRootPrologue.Param { WorldCamera = Camera.main, Nago = mNago });
    }

    private static void TickActor(PrologueActor actor, float dt)
    {
        if (actor.gameObject.activeSelf)
            actor.Tick(dt);
    }

    private void Follow(float dt)
    {
        bool isNagoShown = mNago.gameObject.activeSelf && !IsWindowOpen;
        mCamera.Follow(GetFocus(), isNagoShown ? mNago.PictureBounds : (Bounds?)null, dt);
        if (mStreet != null)
            mStreet.Tick(dt, mCamera.View);
        mUI.Tick(dt);
    }

    private void ShowRoom()
    {
        var bounds = mRoom.Bounds;
        bounds.Expand(ROOM_MARGIN * 2f);
        mCamera.MoveTo(bounds, mNago.Position);
    }

    // 밤거리를 치우고 카페 안으로 들어간다. 화면이 덮여 있을 때 부른다.
    private void EnterRoom()
    {
        if (mStreet == null)
            return;
        mSideFlow.Clear();
        Destroy(mStreet.gameObject);
        mStreet = null;
        UnloadStreetArt();

        mMouse.gameObject.SetActive(false);
        mNago.Init(mRoom, mRoom.StartPosition);
        mCamera.SetPostProcessing(true);
        ShowRoom();
    }

    // 큰 거리 그림이 메모리에 남지 않게 한다. 오브젝트는 이번 프레임 끝에 사라지므로 그 뒤에 내린다.
    private static void UnloadStreetArt() => Observable.NextFrame().Subscribe(_ => Resources.UnloadUnusedAssets());

    private void AskSkip()
    {
        GameInstance.UI.Open<UIPopupConfirm, UIPopupConfirm.Param>(eUIType.PopupConfirm, new UIPopupConfirm.Param
        {
            Title = Localize.Get("Prologue_SkipTitle"),
            Message = Localize.Get("Prologue_SkipMessage"),
            OkText = Localize.Get("Prologue_Skip"),
            CancelText = Localize.Get("Prologue_KeepWatching"),
            IsFullScreen = true,
            OnOk = Finish,
        });
    }

    // 이야기가 중간에 깨져도 로비에는 갈 수 있게 한다.
    private void OnFlowError(Exception exception)
    {
        Logger.Error($"[PrologueDirector] 프롤로그를 끝까지 틀지 못했습니다: {exception}");
        Finish();
    }

    private void Finish()
    {
        if (mIsFinishing)
            return;
        mIsFinishing = true;
        mFlow.Disposable = null;
        mSideFlow.Clear();

        var transition = GameInstance.UI.Transition;
        if (transition != null)
            transition.Play(OnCovered);
        else
            OnCovered();
    }

    private void OnCovered()
    {
        Restore();
        gameObject.SetActive(false);
        Destroy(gameObject);
        if (mStreet != null)
        {
            mStreet = null;
            UnloadStreetArt();
        }
        mOnFinished?.Invoke();
    }

    // 카메라·시간·입력·HUD를 원래대로 돌린다.
    private void Restore()
    {
        if (mIsRestored)
            return;
        mIsRestored = true;

        mCamera?.Restore();
        if (GameInstance.Time != null)
            GameInstance.Time.TimeScale = mOriginTimeScale;
        if (GameInstance.Input != null)
            GameInstance.Input.enabled = true;
        if (GameInstance.UI != null)
        {
            GameInstance.UI.Close(eUIType.RootIntro);
            if (GameInstance.UI.HudController != null)
                GameInstance.UI.HudController.gameObject.SetActive(true);
        }
    }
}
