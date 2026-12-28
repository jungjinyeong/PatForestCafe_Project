using System;
using CTable;
using UniRx;
using UnityEngine;

// 첫날 아침: 나고가 깨고 쥐가 찾아온다. 낙엽을 화덕에 밀어 넣어 불을 피우고, 픽업대를 놓고, 첫 커피를 내린다.
public partial class PrologueDirector
{
    private const int LEAF_COUNT = 26;
    // 낙엽을 다 넣었을 때의 불. 그다음 저절로 1까지 타오른다.
    private const float LEAF_FIRE = 0.6f;
    // 말하러 올 때 나고 옆에 서는 거리.
    private const float TALK_DISTANCE = 2f;
    // 픽업대 그림에서 윗면까지의 높이.
    private const float PICKUP_TOP = 28f * PIXEL;
    // 픽업대 앞에 나란히 서는 간격.
    private const float STAND_GAP = 1.2f;
    private const float GHOST_ALPHA = 0.5f;
    // 머리에 인 픽업대는 머리에 살짝 걸치고, 잔은 배 앞에 든다.
    private static readonly Vector2 CARRY_OFFSET = new Vector2(0f, -2f * PIXEL);
    private static readonly Vector2 NAGO_CUP_OFFSET = new Vector2(9f * PIXEL, -32f * PIXEL);
    private static readonly Vector2 MOUSE_CUP_OFFSET = new Vector2(0f, -17f * PIXEL);

    private const float CUP_FULL_SECONDS = 3.4f;
    private const float CUP_MIN_LEVEL = 0.22f;
    private const float CUP_MAX_LEVEL = 1.08f;
    private const float CUP_HALF_LEVEL = 0.55f;
    private const float CUP_OVER_LEVEL = 0.93f;

    private int mBurnedCount;
    private float mCupLevel;
    // 쥐가 바닥에 내려놓은 픽업대.
    private Rect mDroppedRect;

    private Transform PickupProp => mProps.Get(eFurnitureType.PickupTable);
    private SpriteRenderer PickupPicture => mProps.GetPicture(eFurnitureType.PickupTable);
    private Vector2 MouseSpot => new Vector2(mRoom.PickupRect.center.x, mRoom.PickupRect.yMin - 0.5f);

    private IObservable<Unit> PlayFirstMorning() => Sequence(WakeUp(), MeetMouse(), SweepLeaves(), BringPickupTable(), PlacePickupTable(), MakeCoffee(), ServeCoffee());

    private IObservable<Unit> WakeUp()
    {
        return Sequence(
            Do(() =>
            {
                EnterRoom();
                mNago.SetPose(eProloguePose.Sleep);
                mLeaves = new PrologueLeaves(mRoom, transform, mLeafSprites, LEAF_COUNT, mNago.Position);
            }),
            // 저장 칸을 고르고 왔으면 화면 전환이 걷힌 뒤에 해설이 나온다.
            Until(_ => !IsTransitionPlaying),
            Do(() => mUI.ShowCaption(Localize.Get("Prologue_NextMorning"))),
            OpenIris(),
            Wait(1.1f),
            Do(() => mNago.SetPose(eProloguePose.Idle)),
            Wait(0.6f),
            Do(() => mUI.HideCaption()));
    }

    private IObservable<Unit> MeetMouse()
    {
        return Sequence(
            Enter(mMouse, GetTalkSpot, MOUSE_SPEED),
            Do(() => mMouse.SetPose(eProloguePose.Joy)),
            Talk(mMouse, "Prologue_MouseHello"),
            Do(() => mMouse.SetPose(eProloguePose.Idle)),
            Talk(mMouse, "Prologue_MouseHole"),
            Talk(mNago, "Prologue_NagoTree"),
            Talk(mMouse, "Prologue_MouseCafe"),
            Talk(mMouse, "Prologue_MouseLeaves"));
    }

    #region Leaves

    private IObservable<Unit> SweepLeaves()
    {
        return Sequence(
            Do(() =>
            {
                mFocusActor = null;
                mCanWalk = true;
                mUI.ShowGuide((Localize.Get("Prologue_KeyMove"), Localize.Get("Prologue_PushLeaves")), (Localize.Get("Prologue_KeySpace"), Localize.Get("Prologue_SweepLeaves")));
            }),
            Until(TickLeaves),
            Do(() =>
            {
                mCanWalk = false;
                mNago.Stop();
                mUI.HideGuide();
                mUI.HideMarker();
            }),
            Run(1f, p => mFire.Level = Mathf.Lerp(LEAF_FIRE, 1f, p)));
    }

    private bool TickLeaves(float dt)
    {
        mLeaves.Push(mNago.Position, mNago.Velocity);
        int burned = mLeaves.Tick(dt);
        if (burned > 0)
        {
            mBurnedCount += burned;
            mFire.Level = LEAF_FIRE * mBurnedCount / LEAF_COUNT;
            mFire.Flare();
        }

        // 화덕을 가리키다가, 남은 잎이 모두 화면 밖이면 가장 가까운 잎을 가리킨다.
        if (mLeaves.TryGetNearest(mNago.Position, out var nearest))
        {
            bool isLeafVisible = mUI.IsOnScreen(nearest, 0f);
            mUI.ShowMarker(isLeafVisible ? new Vector2(mRoom.OvenRect.center.x, GetPictureTop(eFurnitureType.Oven)) : nearest, null);
        }
        return mLeaves.Count == 0;
    }

    private void Sweep(Vector2 direction)
    {
        mNago.Stop();
        mNago.SetDirection(direction);
        mNago.Spin();
        mLeaves.Sweep(mNago.Position, direction);
    }

    #endregion

    #region Pickup Table

    private IObservable<Unit> BringPickupTable()
    {
        return Sequence(
            Talk(mMouse, "Prologue_MouseWarm"),
            Talk(mMouse, "Prologue_MouseWait"),
            Leave(mMouse, MOUSE_SPEED),
            Wait(0.9f),
            Do(() =>
            {
                mMouse.Init(mRoom, mRoom.DoorPosition);
                mMouse.SetItem(PickupPicture.sprite, CARRY_OFFSET);
            }),
            Walk(mMouse, () => mRoom.DoorInside, MOUSE_CARRY_SPEED),
            Do(DropPickupTable),
            Wait(0.5f),
            Talk(mMouse, "Prologue_MouseHeavy"));
    }

    // 쥐 옆 바닥에 쿵 내려놓는다.
    private void DropPickupTable()
    {
        mMouse.SetItem(null, Vector2.zero);
        var center = mRoom.GetNearestWalkable(mMouse.Position + Vector2.right * 1.2f);
        mDroppedRect = GetCell(center);
        ShowPickup(center, 1f);
        mSparks.Burst(mDustSprite, new Vector2(center.x, mDroppedRect.yMin + 0.1f), 10, 1.6f, 0.35f, 0f, 0.5f, mRoom.GetOrder(mDroppedRect.yMin) + 1);
        mCamera.Shake();
    }

    private IObservable<Unit> PlacePickupTable()
    {
        return Sequence(
            Act(() => mDroppedRect, () => GetPictureTop(eFurnitureType.PickupTable), "Prologue_Lift"),
            Do(() =>
            {
                mNago.SetItem(PickupPicture.sprite, CARRY_OFFSET);
                mWalkSpeed = NAGO_CARRY_SPEED;
                ShowPickup(mRoom.PickupRect.center, GHOST_ALPHA);
            }),
            Act(() => mRoom.PickupRect, () => GetPictureTop(eFurnitureType.PickupTable), "Prologue_PlaceHere"),
            Do(() =>
            {
                mNago.SetItem(null, Vector2.zero);
                mWalkSpeed = NAGO_SPEED;
                ShowPickup(mRoom.PickupRect.center, 1f);
                mRoom.Block(mRoom.PickupRect);
                mSparks.Burst(mDustSprite, new Vector2(mRoom.PickupRect.center.x, mRoom.PickupRect.yMin + 0.1f), 8, 1.2f, 0.35f, 0f, 0.4f, mRoom.GetOrder(mRoom.PickupRect.yMin) + 1);
            }),
            StepAside(),
            Wait(0.4f));
    }

    private void ShowPickup(Vector2 center, float alpha)
    {
        PickupProp.gameObject.SetActive(true);
        PickupProp.position = new Vector3(center.x, center.y, PickupProp.position.z);
        PickupPicture.color = new Color(1f, 1f, 1f, alpha);
        PickupPicture.sortingOrder = mRoom.GetOrder(center.y - 0.5f);
    }

    // 픽업대를 놓은 자리에 나고가 서 있었으면 옆 칸으로 비켜선다.
    private IObservable<Unit> StepAside()
    {
        return Observable.Defer(() =>
        {
            if (mRoom.CanStand(mNago.Position))
                return Observable.ReturnUnit();
            mNago.Stop();
            mNago.SetPathSpeed(NAGO_SPEED);
            mNago.AddPoint(mRoom.GetNearestWalkable(mNago.Position));
            return Until(_ => !mNago.IsOnPath);
        });
    }

    #endregion

    #region Coffee

    private IObservable<Unit> MakeCoffee()
    {
        return Sequence(
            Do(() => mFocusActor = mMouse),
            // 나고가 쥐가 설 자리에 있으면 먼저 비켜 준다. 그 뒤로는 그 칸에 들어가지 못한다.
            Observable.Defer(() => Vector2.Distance(mNago.Position, MouseSpot) < STAND_GAP ? Walk(mNago, () => MouseSpot + Vector2.left * STAND_GAP, NAGO_SPEED) : Observable.ReturnUnit()),
            Walk(mMouse, () => MouseSpot, MOUSE_SPEED),
            Do(() => mRoom.Block(GetCell(MouseSpot))),
            Talk(mMouse, "Prologue_MouseCoffee"),
            Act(() => mRoom.CounterRect, () => GetPictureTop(eFurnitureType.Counter), "Prologue_Brew"),
            Do(() =>
            {
                mCupLevel = 0f;
                mUI.ShowGuide((Localize.Get("Prologue_KeySpace"), Localize.Get("Prologue_BrewGuide")));
            }),
            Until(FillCup),
            Wait(0.5f),
            Do(() =>
            {
                mUI.HideCup();
                mUI.HideGuide();
                mNago.SetItem(CupSprite, NAGO_CUP_OFFSET);
            }));
    }

    private static Sprite CupSprite => GameIcons.Get("world_cup");

    // 누르는 동안 차오른다. 조금이라도 채운 뒤 놓으면 멈추고, 넘치면 저절로 끝난다.
    private bool FillCup(float dt)
    {
        bool isHolding = mInput.IsHolding;
        if (isHolding)
            mCupLevel = Mathf.Min(CUP_MAX_LEVEL, mCupLevel + dt / CUP_FULL_SECONDS);
        mUI.ShowCup(mCupLevel);
        return mCupLevel >= CUP_MAX_LEVEL || (!isHolding && mCupLevel >= CUP_MIN_LEVEL);
    }

    private IObservable<Unit> ServeCoffee()
    {
        return Sequence(
            Act(() => mRoom.PickupRect, () => GetPictureTop(eFurnitureType.PickupTable), "Prologue_Serve"),
            Do(() =>
            {
                mNago.SetItem(null, Vector2.zero);
                mFocusActor = mMouse;
                ShowCupOnPickup(true);
            }),
            Wait(0.7f),
            Do(() =>
            {
                ShowCupOnPickup(false);
                mMouse.SetItem(CupSprite, MOUSE_CUP_OFFSET);
            }),
            Wait(0.4f),
            Cheer(0.75f, mMouse),
            Observable.Defer(() => Talk(mMouse, GetCupResultKey())),
            Do(() => mMouse.SetItem(null, Vector2.zero)));
    }

    private string GetCupResultKey()
    {
        if (mCupLevel < CUP_HALF_LEVEL)
            return "Prologue_CupSmall";
        return mCupLevel < CUP_OVER_LEVEL ? "Prologue_CupGood" : "Prologue_CupOver";
    }

    private void ShowCupOnPickup(bool isShown)
    {
        if (mCupOnPickup == null)
        {
            mCupOnPickup = new GameObject("Cup").AddComponent<SpriteRenderer>();
            mCupOnPickup.transform.SetParent(transform, false);
            mCupOnPickup.sprite = CupSprite;
            var sprite = mCupOnPickup.sprite;
            mCupOnPickup.transform.position = new Vector3(mRoom.PickupRect.center.x, mRoom.PickupRect.yMin + PICKUP_TOP + sprite.pivot.y * PIXEL, 0f);
            mCupOnPickup.sortingOrder = PickupPicture.sortingOrder + 1;
        }
        mCupOnPickup.gameObject.SetActive(isShown);
    }

    private SpriteRenderer mCupOnPickup;

    #endregion

    // center를 가운데로 하는 한 칸.
    private static Rect GetCell(Vector2 center) => new Rect(center - Vector2.one * 0.5f, Vector2.one);

    private float GetPictureTop(eFurnitureType type) => mProps.GetPicture(type).bounds.max.y;

    // 나고 옆에서 출입구에 가까운 쪽.
    private Vector2 GetTalkSpot()
    {
        float side = mRoom.DoorPosition.x < mNago.Position.x ? -1f : 1f;
        var spot = mNago.Position + new Vector2(side * TALK_DISTANCE, 0f);
        return mRoom.CanStand(spot) ? spot : mNago.Position - new Vector2(side * TALK_DISTANCE, 0f);
    }
}
