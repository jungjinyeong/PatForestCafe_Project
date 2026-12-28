using System;
using UniRx;
using UnityEngine;

// 장면을 이루는 작은 단계(말하기, 걷기, 기다리기, 할 일). 장면은 이것을 Sequence로 이어 만든다.
// 시간은 PrologueDirector.Update가 넘기는 실제 시간이라, 건너뛸지 묻는 동안에는 함께 멈춘다.
public partial class PrologueDirector
{
    // 할 일의 자리에 이만큼(칸) 다가가면 할 수 있다.
    private const float ACTION_DISTANCE = 1f;
    // 나고를 눌러 꼬리를 휘두르게 하는 범위.
    private const float NAGO_PRESS_RADIUS = 0.8f;
    private const float NAGO_BODY_HEIGHT = 0.7f;
    private const float IRIS_SECONDS = 1.5f;

    // 나고가 가서 하는 일 하나.
    private class ActionTarget
    {
        public Rect Rect;
        // 표시를 띄우는 높이(월드 y).
        public float Top;
        public string Label;
        // 자리에서 이만큼(칸) 떨어져서도 할 수 있다.
        public float Range;
        // 나고가 선 자리에서 바로 하는 일. 걷지 않고, 어디를 눌러도 된다.
        public bool IsHere;
        public Action OnDone;
    }

    private readonly Subject<float> mTicked = new Subject<float>();
    // 플레이어가 나고를 움직일 수 있는지.
    private bool mCanWalk;
    private float mWalkSpeed = NAGO_SPEED;
    private ActionTarget mAction;
    // 나고와 함께 보여 줄 캐릭터. 없으면 나고만 따라간다.
    private PrologueActor mFocusActor;
    // 밤거리에서 카메라를 묶어 둔 가로 자리(도트).
    private float? mFocusX;
    // 이 시간 동안 나고가 멈칫한다.
    private float mStartleLeft;

    private bool IsWindowOpen => mStreet != null && mStreet.Window.gameObject.activeSelf;
    private static bool IsTransitionPlaying => GameInstance.UI.Transition != null && GameInstance.UI.Transition.IsPlaying;

    private static IObservable<Unit> Sequence(params IObservable<Unit>[] steps) => Observable.Concat(steps).AsSingleUnitObservable();

    private static IObservable<Unit> Together(params IObservable<Unit>[] steps) => Observable.WhenAll(steps);

    private static IObservable<Unit> Do(Action action) => RxTween.Do(action);

    // seconds 동안 매 프레임 0→1 진행률을 넘긴다.
    private IObservable<Unit> Run(float seconds, Action<float> onProgress)
    {
        return Observable.Defer(() =>
        {
            float elapsed = 0f;
            onProgress?.Invoke(0f);
            return Until(dt =>
            {
                elapsed += dt;
                onProgress?.Invoke(Mathf.Clamp01(elapsed / seconds));
                return elapsed >= seconds;
            });
        });
    }

    // 장면을 기다리게 하지 않고 옆에서 돌린다.
    private void Launch(IObservable<Unit> flow) => flow.Subscribe(_ => { }, OnFlowError).AddTo(mSideFlow);

    // 화면을 덮고 그동안 onCovered를 한 뒤 다시 걷는다.
    private IObservable<Unit> Cover(Action onCovered)
    {
        return Observable.Defer(() =>
        {
            if (GameInstance.UI.Transition == null)
                onCovered();
            else
                GameInstance.UI.Transition.Play(onCovered);
            return Until(_ => !IsTransitionPlaying);
        });
    }

    // 저장 칸을 고르고 왔으면 화면 전환이 걷힌 뒤, center에서 둥글게 열린다. center가 없으면 나고 자리다.
    private IObservable<Unit> OpenIris(Func<Vector2> center = null)
    {
        return Sequence(
            Until(_ => !IsTransitionPlaying),
            Run(IRIS_SECONDS, p => mUI.SetIris(p * p, center != null ? center() : mNago.Position + Vector2.up * NAGO_BODY_HEIGHT)));
    }

    private IObservable<Unit> Wait(float seconds) => Run(seconds, null);

    // 매 프레임 isDone에 지난 시간을 넘기고, true를 돌려준 프레임에 끝난다.
    private IObservable<Unit> Until(Func<float, bool> isDone) => mTicked.Where(isDone).First().AsUnitObservable();

    // isBelow = 말풍선을 발 아래에 놓는다(머리 위에 보여 줄 것이 있을 때).
    private IObservable<Unit> Talk(PrologueActor speaker, string key, bool isBelow = false)
    {
        return Observable.Defer(() =>
        {
            LookAtEachOther(speaker);
            mUI.ShowLine(speaker, Localize.Get(key), isBelow);
            return WaitNextLine();
        });
    }

    private IObservable<Unit> WaitNextLine() => Until(_ => mInput.IsNextPressed && mUI.NextLine());

    private IObservable<Unit> Walk(PrologueActor actor, Func<Vector2> target, float speed)
    {
        return Observable.Defer(() =>
        {
            actor.WalkTo(target(), speed);
            return Until(_ => !actor.IsOnPath);
        });
    }

    // 출입구 문턱에 나타나 target까지 걸어 들어온다.
    private IObservable<Unit> Enter(PrologueActor actor, Func<Vector2> target, float speed)
    {
        return Sequence(
            Do(() =>
            {
                actor.Init(mRoom, mRoom.DoorPosition);
                mFocusActor = actor;
            }),
            Walk(actor, target, speed),
            Do(() => actor.Face(mNago.Position)));
    }

    // 출입구로 나가 사라진다.
    private IObservable<Unit> Leave(PrologueActor actor, float speed)
    {
        return Observable.Defer(() =>
        {
            actor.WalkTo(mRoom.DoorPosition, speed);
            actor.AddPoint(mRoom.DoorPosition);
            return Until(_ => !actor.IsOnPath).Do(_ => actor.gameObject.SetActive(false));
        });
    }

    private IObservable<Unit> Cheer(float seconds, params PrologueActor[] actors)
    {
        return Sequence(
            Do(() => Array.ForEach(actors, a => a.SetPose(eProloguePose.Joy))),
            Wait(seconds),
            Do(() => Array.ForEach(actors, a => a.SetPose(eProloguePose.Idle))));
    }

    // 플레이어가 나고를 rect 가까이 데려가 Space나 누르기로 일을 하면 끝난다.
    private IObservable<Unit> Act(Func<Rect> rect, Func<float> top, string key, float range = ACTION_DISTANCE)
    {
        return Observable.Defer(() =>
        {
            mFocusActor = null;
            mCanWalk = true;
            return WaitAction(new ActionTarget { Rect = rect(), Top = top(), Label = Localize.Get(key), Range = range });
        });
    }

    // 나고가 선 자리에서 바로 하는 일.
    private IObservable<Unit> ActHere(string key)
    {
        return Observable.Defer(() => WaitAction(new ActionTarget
        {
            Rect = new Rect(mNago.Position, Vector2.zero),
            Top = mNago.HeadPosition.y,
            Label = Localize.Get(key),
            IsHere = true,
        }));
    }

    private IObservable<Unit> WaitAction(ActionTarget action)
    {
        bool isDone = false;
        action.OnDone = () => isDone = true;
        mAction = action;
        return Until(_ => isDone);
    }

    private void LookAtEachOther(PrologueActor speaker)
    {
        if (speaker == mNago)
        {
            if (mFocusActor != null)
                mNago.Face(mFocusActor.Position);
            return;
        }
        mFocusActor = speaker;
        speaker.Face(mNago.Position);
        mNago.Face(speaker.Position);
    }

    // 말하는 상대가 있으면 둘의 가운데를 본다.
    private Vector2 GetFocus()
    {
        if (IsWindowOpen)
            return mStreet.Window.Center;
        if (mStreet != null)
            return mFocusX.HasValue ? mStreet.GetFocus(mFocusX.Value) : mStreet.GetFocus(mNago, mFocusActor);

        var center = Vector2.up * NAGO_BODY_HEIGHT;
        if (mFocusActor == null || !mFocusActor.gameObject.activeSelf)
            return mNago.Position + center;
        return (mNago.Position + mFocusActor.Position) * 0.5f + center;
    }

    private void UpdateControl(float dt)
    {
        if (!mCanWalk && mAction == null)
            return;

        mStartleLeft -= dt;
        var direction = mInput.ReadDirection(mStreet != null);
        if (mStartleLeft > 0f)
            mNago.Stop();
        else if (mCanWalk && direction != Vector2Int.zero)
            mNago.Step(direction, mWalkSpeed, dt);

        bool isPressed = mInput.TryGetPress(mCamera.Camera, out var position);
        if (mAction != null)
            UpdateAction(isPressed, position);
        else if (mLeaves != null && mInput.IsInteractPressed)
            Sweep(mNago.Direction);
        else if (mLeaves != null && isPressed && IsOnNago(position))
            Sweep(mLeaves.TryGetSweepDirection(mNago.Position, out var toLeaf) ? toLeaf : mNago.Direction);
        else if (isPressed)
            mNago.WalkTo(position, mWalkSpeed);
    }

    private void UpdateAction(bool isPressed, Vector2 position)
    {
        var action = mAction;
        bool isNear = action.IsHere || PrologueRoom.GetDistance(action.Rect, mNago.Position) <= action.Range;
        bool isOnTarget = isPressed && (action.IsHere || mUI.IsOnAction(mInput.PointerPosition)
            || (action.Rect.Contains(position) || new Rect(action.Rect.x, action.Rect.y, action.Rect.width, action.Top - action.Rect.y).Contains(position)));
        if (isNear && (mInput.IsInteractPressed || isOnTarget))
        {
            mAction = null;
            mCanWalk = false;
            mNago.Stop();
            if (!action.IsHere)
                mNago.Face(action.Rect.center);
            mUI.HideMarker();
            action.OnDone();
            return;
        }

        if (isPressed && !action.IsHere)
            mNago.WalkTo(position, mWalkSpeed);
        mUI.ShowMarker(new Vector2(action.Rect.center.x, action.Top), isNear ? action.Label : null);
    }

    private bool IsOnNago(Vector2 position) => Vector2.Distance(position, mNago.Position + Vector2.up * NAGO_BODY_HEIGHT) <= NAGO_PRESS_RADIUS;
}
