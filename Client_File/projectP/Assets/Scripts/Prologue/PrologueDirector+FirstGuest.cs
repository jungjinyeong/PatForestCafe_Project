using System;
using UniRx;
using UnityEngine;

// 첫 손님: 간판 대신 단추를 벽에 걸고, 어젯밤 창밖에 있던 토끼를 손님으로 맞는다.
public partial class PrologueDirector
{
    // 벽의 빈 자리 아래 바닥에서 할 수 있다.
    private const float WALL_ACTION_HEIGHT = 1.4f;

    private SpriteRenderer mButton;

    private IObservable<Unit> PlayFirstGuest(bool isFirst) =>
        Sequence(isFirst ? PrepareFirstGuest() : Observable.ReturnUnit(), HangButton(), WelcomeRabbit());

    // 첫날 아침이 끝난 모습: 화덕이 타고, 픽업대가 놓여 있고, 쥐가 그 앞에 서 있다.
    private IObservable<Unit> PrepareFirstGuest()
    {
        return Sequence(
            Do(() =>
            {
                mFire.Level = 1f;
                ShowPickup(mRoom.PickupRect.center, 1f);
                mRoom.Block(mRoom.PickupRect);
                mMouse.Init(mRoom, MouseSpot);
                mRoom.Block(GetCell(MouseSpot));
                mNago.Init(mRoom, mRoom.GetNearestWalkable(MouseSpot + Vector2.left * STAND_GAP));
                mFocusActor = mMouse;
                ShowRoom();
            }),
            OpenIris());
    }

    private IObservable<Unit> HangButton()
    {
        IDisposable blink = null;
        return Sequence(
            Talk(mMouse, "Prologue_MouseSign"),
            Do(() =>
            {
                mButton = new GameObject("Button").AddComponent<SpriteRenderer>();
                mButton.transform.SetParent(transform, false);
                mButton.transform.position = mRoom.ButtonPosition;
                mButton.sprite = mButtonSprite;
                mButton.sortingOrder = PrologueRoom.ORDER_WALL;
                float time = 0f;
                blink = mTicked.Subscribe(dt =>
                {
                    time += dt;
                    mButton.color = new Color(1f, 1f, 1f, 0.3f + 0.25f * Mathf.Sin(time * 5f));
                });
            }),
            Act(GetWallRect, () => mButton.bounds.max.y, "Prologue_HangButton"),
            Do(() =>
            {
                blink.Dispose();
                mButton.color = Color.white;
                mSparks.Burst(mSparkSprite, mRoom.ButtonPosition, 14, 1.8f, 1f, 2.5f, 0.8f, PrologueRoom.ORDER_WALL + 1);
            }),
            Wait(1f),
            Talk(mNago, "Prologue_NagoButton", isBelow: true));
    }

    private Rect GetWallRect()
    {
        var center = mRoom.ButtonPosition;
        return new Rect(center.x - 0.5f, center.y - WALL_ACTION_HEIGHT, 1f, WALL_ACTION_HEIGHT);
    }

    private IObservable<Unit> WelcomeRabbit()
    {
        return Sequence(
            Enter(mRabbit, GetTalkSpot, RABBIT_SPEED),
            Talk(mRabbit, "Prologue_RabbitOpen"),
            Talk(mRabbit, "Prologue_RabbitYesterday"),
            Cheer(0.9f, mNago),
            Talk(mNago, "Prologue_NagoWelcome"),
            Talk(mNago, "Prologue_NagoCafe"),
            // 토끼는 픽업대 앞 쥐 옆에, 나고는 쥐의 다른 쪽 옆에 선다.
            Together(
                Walk(mRabbit, () => MouseSpot + Vector2.right * STAND_GAP, RABBIT_SPEED),
                Walk(mNago, () => MouseSpot + Vector2.left * STAND_GAP, NAGO_SPEED)),
            Do(() =>
            {
                mFocusActor = mMouse;
                mNago.Face(mMouse.Position);
                mRabbit.Face(mMouse.Position);
            }),
            Cheer(1.6f, mNago, mMouse, mRabbit));
    }
}
