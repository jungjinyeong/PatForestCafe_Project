using System;
using UniRx;
using UnityEngine;

// 바깥 장면: 막차에서 내린 나고가 불 켜진 창 앞을 서성이다, 쥐를 따라 숲속 나무 구멍에서 잠든다.
// 자리는 거리 그림의 도트(PrologueStreet), 시간과 빠르기는 웹 시안을 따른다.
public partial class PrologueDirector
{
    private const float GROUND = PrologueStreet.GROUND;
    private const float STOP = PrologueStreet.STOP;
    private const float CAFE_WINDOW = PrologueStreet.CAFE_WINDOW;
    private const float TREE = PrologueStreet.TREE;

    // 화면이 가장 넓어도(640도트) 처음에는 보이지 않는 자리에서 들어온다.
    private const float BUS_START = STOP - 520f;
    private const float BUS_STOP = STOP - 186f;
    private const float BUS_LEAVE = STOP + 900f;
    private const float BUS_DOOR = 104f;
    private const float BUS_FOCUS = STOP + 40f;
    // 이만큼 걸으면 걷기 안내를 닫는다.
    private const float WALK_GUIDE_DISTANCE = 70f;

    private const float DUSK_DARK = 0.25f;
    private const float SHOP_DARK = 0.45f;
    private const float DARK_PER_SHOP = 0.2f;
    private const float STARTLE_SECONDS = 0.5f;
    private const float FOG_UP_SECONDS = 1.8f;
    // 창가에서 말풍선 꼬리가 오는 높이(화면 아래에서). 나고의 귀 바로 위라 안에 있는 손님 얼굴을 가리지 않는다.
    private const float WINDOW_LINE_HEIGHT = 42f;

    private const float BENCH = STOP + 30f;
    private const float BENCH_HEIGHT = 14f * PIXEL;
    private const float MOUSE_LAMP_SPEED = 70f * PIXEL;
    private const float MOUSE_GUIDE_SPEED = 92f * PIXEL;
    private const float MOUSE_LEAVE_SPEED = 80f * PIXEL;
    // 나고가 이만큼 따라오면 쥐가 다시 앞장선다.
    private const float GUIDE_GAP = 74f;
    private const float BARK_SECONDS = 1.8f;
    private const float MOUSE_TREE = TREE + 66f;
    // 등불은 앞으로 뻗은 손에, 바닥에서 3도트 위로 든다(쥐의 키 26도트).
    private static readonly Vector2 LAMP_OFFSET = new Vector2(12f * PIXEL, -23f * PIXEL);

    private const float DREAM_SECONDS = 6.2f;
    // 놓으면 이 빠르기로 도로 줄어든다(자라는 빠르기의 몇 배).
    private const float DREAM_FALL_RATE = 0.6f;
    private const float DREAM_SPARKS_PER_SECOND = 30f;
    private const float DOOR_RADIUS = 36f;

    #region Last Bus

    private IObservable<Unit> PlayLastBus()
    {
        return Sequence(
            Do(() =>
            {
                SetNight(0f, true, true);
                mNago.gameObject.SetActive(false);
                mStreet.BusX = BUS_START;
                mStreet.IsBusRunning = true;
                mStreet.Title = 1f;
                mFocusX = BUS_FOCUS;
                mCamera.MoveTo(mStreet.Bounds, mStreet.GetFocus(BUS_FOCUS));
            }),
            OpenIris(() => mStreet.GetFocus(BUS_FOCUS)),
            Run(2.6f, p => mStreet.BusX = Mathf.Lerp(BUS_START, BUS_STOP, 1f - Mathf.Pow(1f - p, 3f))),
            Do(() =>
            {
                mStreet.IsBusRunning = false;
                mUI.ShowGuide((Localize.Get("Prologue_KeySpace"), Localize.Get("Prologue_GetOff")));
            }),
            Until(_ => mInput.IsNextPressed),
            Do(() =>
            {
                mUI.HideGuide();
                mNago.Init(mStreet, mStreet.Spot(BUS_STOP + BUS_DOOR));
                mNago.Face(mStreet.Spot(STOP));
            }),
            Run(0.35f, p =>
            {
                mNago.Lift = (10f * (1f - p) + Mathf.Sin(p * Mathf.PI) * 8f) * PIXEL;
                mStreet.Title = 1f - p;
            }),
            GoStraight(mNago, STOP - 20f, NAGO_SPEED),
            Wait(0.4f),
            Do(() =>
            {
                mStreet.IsBusRunning = true;
                Launch(Sequence(
                    Run(3.4f, p => mStreet.BusX = Mathf.Lerp(BUS_STOP, BUS_LEAVE, p * p)),
                    Do(() => mStreet.BusX = null)));
                Tell("Prologue_LastBus", 4.2f);
            }),
            Wait(3f),
            EmptyPocket(),
            Do(() =>
            {
                mCanWalk = true;
                mFocusX = null;
                mUI.ShowGuide((Localize.Get("Prologue_KeyMove"), Localize.Get("Prologue_Walk")));
            }),
            WaitWalk(),
            Do(() => mUI.HideGuide()));
    }

    // 주머니에서 보풀과 단추가 튀어나와 땅에 구르고, 단추만 다시 챙긴다.
    private IObservable<Unit> EmptyPocket()
    {
        SpriteRenderer lint = null;
        SpriteRenderer button = null;
        return Sequence(
            ActHere("Prologue_SearchPocket"),
            Do(() =>
            {
                lint = Throw(mStreet.LintSprite, -30f);
                button = Throw(mButtonSprite, 34f);
            }),
            Wait(1.3f),
            Talk(mNago, "Prologue_NagoPocket"),
            Talk(mNago, "Prologue_NagoNothing"),
            Do(() => Destroy(lint.gameObject)),
            Observable.Defer(() =>
            {
                Vector2 from = button.transform.position;
                Vector2 to = mStreet.ToWorld(mStreet.GetX(mNago.Position), GROUND - 18f);
                return Run(0.4f, p => button.transform.position = PrologueSparks.Snap(Vector2.Lerp(from, to, p), mButtonSprite));
            }),
            Do(() => Destroy(button.gameObject)));
    }

    // 나고에게서 옆으로 튀어 땅에서 몇 번 튕긴다. speed는 옆으로 가는 빠르기(도트/초).
    private SpriteRenderer Throw(Sprite sprite, float speed)
    {
        const float GRAVITY = 330f;
        const float BOUNCE = 0.35f;
        const float SLIDE = 0.4f;
        const float REST_SPEED = 20f;

        var item = new GameObject("PocketItem").AddComponent<SpriteRenderer>();
        item.transform.SetParent(mStreet.transform, false);
        item.sprite = sprite;
        item.sharedMaterial = mStreet.ActorMaterial;
        item.sortingOrder = mStreet.GetOrder(GROUND) + 2;

        float half = sprite.rect.height * 0.5f;
        var position = new Vector2(mStreet.GetX(mNago.Position), GROUND - 20f - half);
        var velocity = new Vector2(speed, -130f);
        Launch(Until(dt =>
        {
            if (item == null)
                return true;
            velocity.y += GRAVITY * dt;
            float ground = GROUND + 2f - half;
            if (position.y + velocity.y * dt > ground)
            {
                position.y = ground;
                velocity = new Vector2(velocity.x * SLIDE, velocity.y * -BOUNCE);
                if (Mathf.Abs(velocity.y) < REST_SPEED)
                    velocity = Vector2.zero;
            }
            position += velocity * dt;
            item.transform.position = PrologueSparks.Snap(mStreet.ToWorld(position.x, position.y), sprite);
            return velocity == Vector2.zero;
        }));
        return item;
    }

    private IObservable<Unit> WaitWalk()
    {
        return Observable.Defer(() =>
        {
            float start = mNago.Position.x;
            return Until(_ => Mathf.Abs(mNago.Position.x - start) > WALK_GUIDE_DISTANCE * PIXEL);
        });
    }

    #endregion

    #region Lit Windows

    private IObservable<Unit> PlayLitWindows(bool isFirst)
    {
        return Sequence(
            isFirst ? StartStreet(STOP + 80f, Vector2.right, () => SetNight(DUSK_DARK, true, true)) : Observable.ReturnUnit(),
            Do(() =>
            {
                mCanWalk = true;
                Darken(DUSK_DARK);
            }),
            TurnOffShop(0, "Prologue_ShopNear"),
            TurnOffShop(1, "Prologue_ShopOff"),
            TurnOffShop(2, null),
            Do(() => Darken(1f)),
            ActAt(CAFE_WINDOW, 44f, 108f, "Prologue_LookInside"),
            Cover(() =>
            {
                mStreet.Dark = 1f;
                mStreet.Window.Open();
                mCamera.MoveTo(mStreet.Window.Bounds, mStreet.Window.Center);
            }),
            WipeWindow(),
            Cover(() =>
            {
                mStreet.Window.Close();
                mStreet.IsCafeLit = false;
                mNago.SetDirection(Vector2.left);
                mCamera.MoveTo(mStreet.Bounds, mNago.Position);
            }));
    }

    // 나고가 가게 앞을 지나면 불이 꺼지고 거리가 조금 더 어두워진다.
    private IObservable<Unit> TurnOffShop(int index, string captionKey)
    {
        return Sequence(
            Until(_ =>
            {
                float door = mStreet.GetShopDoorX(index);
                PointTo(mStreet.ToWorld(door, GROUND - 60f));
                return mStreet.GetX(mNago.Position) > door;
            }),
            Do(() =>
            {
                mUI.HideMarker();
                mStreet.SetShopLit(index, false);
                mStartleLeft = STARTLE_SECONDS;
                Darken(SHOP_DARK + index * DARK_PER_SHOP);
                if (captionKey != null)
                    Tell(captionKey, 3f);
            }));
    }

    // 2초에 걸쳐 dark까지 어두워진다. 이미 더 어두우면 그대로 둔다.
    private void Darken(float dark)
    {
        float from = mStreet.Dark;
        Launch(Run(2f, p => mStreet.Dark = Mathf.Max(mStreet.Dark, Mathf.Lerp(from, dark, p))));
    }

    private IObservable<Unit> WipeWindow()
    {
        return Sequence(
            Do(() => mUI.ShowGuideOnTop((Localize.Get("Prologue_KeyMove"), Localize.Get("Prologue_WipeFog")))),
            Until(dt => mStreet.Window.Wipe(mInput.ReadDirection(false), mCamera.Camera.ScreenToWorldPoint(mInput.PointerPosition), dt)),
            Do(() =>
            {
                mUI.HideGuide();
                mStreet.Window.ShowRabbitLook();
            }),
            Wait(1.4f),
            Do(() => mStreet.Window.ShowEveryoneSmile()),
            Wait(1.6f),
            Observable.Defer(() =>
            {
                mUI.ShowLine(() => new Vector2(mCamera.View.center.x, mCamera.View.yMin + WINDOW_LINE_HEIGHT * PIXEL), Localize.Get("Prologue_NagoHappy"));
                return WaitNextLine();
            }),
            Wait(0.4f),
            Run(FOG_UP_SECONDS, p => mStreet.Window.FogUp(p)));
    }

    #endregion

    #region Follow Me

    private IObservable<Unit> PlayFollowMe(bool isFirst)
    {
        return Sequence(
            isFirst ? StartStreet(CAFE_WINDOW, Vector2.left, () => SetNight(1f, false, false)) : Observable.ReturnUnit(),
            Do(() =>
            {
                Tell("Prologue_BackToStop", 4.2f);
                mStreet.Wind = 1f;
            }),
            SitOnBench(),
            MeetGuide(),
            Do(() =>
            {
                mNago.Lift = 0f;
                mNago.SetPose(eProloguePose.Idle);
                mFocusActor = null;
                mStreet.Wind = 1f;
                mStreet.WalkMax = STOP + 220f;
                mCanWalk = true;
            }),
            Guide(STOP - 190f, "Prologue_GuideHere"),
            Guide(920f, "Prologue_GuideBus"),
            Guide(760f, "Prologue_GuideNear"),
            Guide(600f, "Prologue_GuideStep"),
            Guide(MOUSE_TREE, null),
            Do(() =>
            {
                mUI.CloseLine();
                mUI.HideMarker();
                mCanWalk = false;
                mNago.Stop();
            }));
    }

    private IObservable<Unit> SitOnBench()
    {
        return Sequence(
            ActAt(STOP + 4f, 34f, 70f, "Prologue_Sit"),
            GoStraight(mNago, BENCH, NAGO_SPEED),
            Do(() =>
            {
                mNago.SetPose(eProloguePose.Sit);
                mNago.Lift = BENCH_HEIGHT;
                mNago.SetDirection(Vector2.left);
                mStreet.Wind = 2f;
            }),
            Wait(1.6f),
            Talk(mNago, "Prologue_NagoCold"));
    }

    private IObservable<Unit> MeetGuide()
    {
        return Sequence(
            Do(() =>
            {
                mMouse.Init(mStreet, mStreet.Spot(STOP - 370f));
                HoldLamp();
            }),
            GoStraight(mMouse, STOP - 10f, MOUSE_LAMP_SPEED),
            Talk(mMouse, "Prologue_GuideHey"),
            Talk(mMouse, "Prologue_GuideWatched"),
            Talk(mMouse, "Prologue_GuideFollow"));
    }

    // 쥐가 x까지 앞서 가서 한마디 하고, 나고가 따라올 때까지 기다린다.
    private IObservable<Unit> Guide(float x, string key)
    {
        return Sequence(
            GoStraight(mMouse, x, MOUSE_GUIDE_SPEED),
            Do(() =>
            {
                mMouse.SetDirection(Vector2.right);
                if (key != null)
                    mUI.ShowBark(mMouse, Localize.Get(key), BARK_SECONDS);
            }),
            Until(_ =>
            {
                PointTo(mMouse.HeadPosition);
                return mNago.Position.x - mMouse.Position.x < GUIDE_GAP * PIXEL;
            }));
    }

    private void HoldLamp()
    {
        mMouse.SetItem(mStreet.LampSprite, LAMP_OFFSET, isInHand: true);
        mStreet.LampHolder = mMouse;
    }

    #endregion

    #region Tree Night

    private IObservable<Unit> PlayTreeNight(bool isFirst)
    {
        return Sequence(
            isFirst
                ? StartStreet(TREE + 130f, Vector2.left, () =>
                {
                    SetNight(1f, false, false);
                    mMouse.Init(mStreet, mStreet.Spot(MOUSE_TREE));
                    HoldLamp();
                })
                : Observable.ReturnUnit(),
            Do(() => mStreet.Wind = 0f),
            Talk(mMouse, "Prologue_GuideTree"),
            Talk(mMouse, "Prologue_GuideBye"),
            Do(LeaveLamp),
            Wait(0.7f),
            Do(() =>
            {
                Tell("Prologue_LampLeft", 3f);
                // 나고가 나무를 지나쳐 있어도 돌아올 수 있게 한다.
                mStreet.WalkMin = Mathf.Min(TREE - 150f, mStreet.GetX(mNago.Position));
                mStreet.WalkMax = TREE + 240f;
            }),
            ActAt(TREE, 22f, 84f, "Prologue_EnterHole"),
            GoStraight(mNago, TREE, NAGO_SPEED),
            Do(() =>
            {
                mNago.SetPose(eProloguePose.Sit);
                mNago.Lift = -2f * PIXEL;
            }),
            Wait(1.1f),
            Run(0.8f, p => mStreet.Think = p),
            Wait(1.2f),
            Talk(mNago, "Prologue_NagoEnvy", isBelow: true),
            Talk(mNago, "Prologue_NagoMake", isBelow: true),
            Run(0.5f, p => mStreet.Think = 1f - p),
            Dream(),
            OpenDoor());
    }

    // 쥐가 등불을 내려놓고 오던 길로 돌아간다.
    private void LeaveLamp()
    {
        mFocusActor = null;
        mMouse.SetItem(null, Vector2.zero);
        mStreet.LampHolder = null;
        mStreet.HasLeftLamp = true;
        Launch(Sequence(
            GoStraight(mMouse, TREE + 560f, MOUSE_LEAVE_SPEED),
            Do(() => mMouse.gameObject.SetActive(false))));
    }

    // 누르고 있는 동안 나무가 자라고, 놓으면 천천히 도로 줄어든다.
    private IObservable<Unit> Dream()
    {
        float dream = 0f;
        float sparkLeft = 0f;
        int voiceCount = 0;
        return Sequence(
            Do(() =>
            {
                mNago.SetPose(eProloguePose.Sleep);
                mUI.ShowGuide((Localize.Get("Prologue_KeySpace"), Localize.Get("Prologue_Dream")));
            }),
            Until(dt =>
            {
                bool isHolding = mInput.IsHolding;
                dream = Mathf.Max(0f, dream + (isHolding ? dt : -dt * DREAM_FALL_RATE) / DREAM_SECONDS);
                mStreet.Grow = Mathf.SmoothStep(0f, 1f, dream * 1.15f);
                mStreet.Glow = Mathf.Clamp01(dream * 3f);
                mStreet.Lamps = Mathf.Clamp01((dream - 0.5f) * 2.6f);

                sparkLeft += isHolding ? DREAM_SPARKS_PER_SECOND * dt : 0f;
                for (; sparkLeft >= 1f; sparkLeft--)
                    mStreet.AddDreamSpark(mSparkSprite);

                if (voiceCount == 0 && dream > 0.18f)
                {
                    voiceCount++;
                    mUI.ShowVoice(Localize.Get("Prologue_TreeTired"), 1.2f);
                }
                else if (voiceCount == 1 && dream > 0.55f)
                {
                    voiceCount++;
                    mUI.ShowVoice(Localize.Get("Prologue_TreeHome"), 1.8f);
                }
                return dream >= 1f;
            }),
            Do(() => mUI.HideGuide()));
    }

    // 나무에 창과 문이 생기고, 문에서 쏟아지는 빛 속으로 화면이 닫힌다.
    private IObservable<Unit> OpenDoor()
    {
        return Sequence(
            Do(() =>
            {
                mNago.gameObject.SetActive(false);
                mStreet.HasLeftLamp = false;
                mFocusX = TREE;
            }),
            Run(1.2f, p => mStreet.Open = p),
            Wait(1f),
            Do(() =>
            {
                Launch(Run(1.6f, p => mStreet.Warm = p));
                mStreet.BurstDoor(mSparkSprite);
            }),
            Wait(0.9f),
            Run(1.5f, p => SetDoorIris(Mathf.Lerp(mCamera.View.width / PIXEL * 0.7f, DOOR_RADIUS, Mathf.SmoothStep(0f, 1f, p)))),
            Wait(0.7f),
            Run(0.45f, p => SetDoorIris(DOOR_RADIUS * (1f - p))));
    }

    private void SetDoorIris(float radius) => mUI.SetIrisRadius(radius, mStreet.ToWorld(TREE, GROUND - 27f));

    #endregion

    #region Common

    // 이 장면부터 이어 할 때 나고를 x에 세우고 화면을 연다.
    private IObservable<Unit> StartStreet(float x, Vector2 direction, Action onPrepare)
    {
        return Sequence(
            Do(() =>
            {
                mNago.Init(mStreet, mStreet.Spot(x));
                mNago.SetDirection(direction);
                onPrepare();
                mCamera.MoveTo(mStreet.Bounds, mStreet.GetFocus(mNago, null));
            }),
            OpenIris());
    }

    private void SetNight(float dark, bool isShopLit, bool isCafeLit)
    {
        mStreet.Dark = dark;
        mStreet.IsCafeLit = isCafeLit;
        for (int i = 0; i < PrologueStreet.SHOP_COUNT; i++)
            mStreet.SetShopLit(i, isShopLit);
    }

    private void Tell(string key, float seconds) => mUI.ShowCaption(Localize.Get(key), seconds);

    // 가야 할 곳이 화면 밖이면 가장자리 화살표로 알려 준다.
    private void PointTo(Vector2 position)
    {
        if (mUI.IsOnScreen(position, 0f))
            mUI.HideMarker();
        else
            mUI.ShowMarker(position, null);
    }

    // x에서 양옆으로 radius 안에 서면 할 수 있는 일. height는 표시를 띄우는 높이(도트).
    private IObservable<Unit> ActAt(float x, float radius, float height, string key)
    {
        return Act(
            () => new Rect(mStreet.ToWorld(x - radius, GROUND) + Vector2.down * 0.5f, new Vector2(radius * 2f * PIXEL, 1f)),
            () => mStreet.ToWorld(x, GROUND - height).y,
            key,
            0f);
    }

    private IObservable<Unit> GoStraight(PrologueActor actor, float x, float speed)
    {
        return Observable.Defer(() =>
        {
            actor.GoStraight(mStreet.Spot(x), speed);
            return Until(_ => !actor.IsOnPath);
        });
    }

    #endregion
}
