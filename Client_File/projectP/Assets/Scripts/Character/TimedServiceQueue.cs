using System;
using System.Collections.Generic;

// 한 번에 한 손님씩 일정 시간 동안 처리하는 결제 시설(계산대·키오스크) 공통 대기열.
// 동시에 도착한 손님은 온 순서대로 기다렸다가 앞 손님 막대가 끝나면 차례로 처리된다. 시설이 매 프레임 Tick을 부른다.
// isValid: 기다리는 사이 손님이 떠났으면 false — 그 요청은 건너뛴다.
public class TimedServiceQueue
{
    private struct Request
    {
        public Action OnComplete;
        public Func<bool> IsValid;
    }

    private readonly WorldGaugeBar mGauge;
    private readonly Func<float> mGetDuration;
    private readonly Queue<Request> mWaiting = new Queue<Request>();
    private Request mCurrent;
    private float mElapsed;
    private bool mIsBusy;

    public TimedServiceQueue(WorldGaugeBar gauge, Func<float> getDuration)
    {
        mGauge = gauge;
        mGetDuration = getDuration;
    }

    public void Enqueue(Action onComplete, Func<bool> isValid)
    {
        mWaiting.Enqueue(new Request { OnComplete = onComplete, IsValid = isValid });
        if (!mIsBusy)
            StartNext();
    }

    // dt = 영업 쪽 시간(초).
    public void Tick(float dt)
    {
        if (!mIsBusy)
            return;

        // 처리 중인 손님이 떠났으면 막대를 끝까지 채우지 않고 다음 손님으로 넘어간다.
        if (mCurrent.IsValid != null && !mCurrent.IsValid())
        {
            StartNext();
            return;
        }

        mElapsed += dt;
        float duration = mGetDuration();
        mGauge.SetRatio(duration > 0f ? mElapsed / duration : 1f);
        if (mElapsed < duration)
            return;

        var done = mCurrent.OnComplete;
        StartNext();
        done?.Invoke();
    }

    private void StartNext()
    {
        mElapsed = 0f;
        mIsBusy = false;
        mCurrent = default;
        while (mWaiting.Count > 0 && !mIsBusy)
        {
            var next = mWaiting.Dequeue();
            if (next.IsValid != null && !next.IsValid())
                continue;
            mCurrent = next;
            mIsBusy = true;
        }

        mGauge.SetRatio(0f);
        mGauge.SetVisible(mIsBusy);
    }
}
