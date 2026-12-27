using System;
using UniRx;
using UnityEngine;

// 코루틴 대신 쓰는 진행률 트윈 헬퍼. 구독 시점부터 seconds 동안 매 프레임 0→1 진행률을 넘기고, 1을 넘긴 프레임에 완료된다.
// Concat/SelectMany로 이어 붙여 연출 시퀀스를 만든다.
// 시간은 realtimeSinceStartup: timeScale에 묶이지 않고, 프레임 도중 늦게 구독해도(Time.unscaledTime은 프레임 시작 값) 시작 시각이 정확하다.
public static class RxTween
{
    public static IObservable<Unit> Run(float seconds, Action<float> onProgress)
    {
        return Observable.Defer(() =>
        {
            float start = Time.realtimeSinceStartup;
            onProgress?.Invoke(0f);

            if (seconds <= 0f)
            {
                onProgress?.Invoke(1f);
                return Observable.ReturnUnit();
            }

            return Observable.EveryUpdate()
                .Select(_ => Mathf.Clamp01((Time.realtimeSinceStartup - start) / seconds))
                .Do(p => onProgress?.Invoke(p))
                .Where(p => p >= 1f)
                .First()
                .AsUnitObservable();
        });
    }

    // 도트 화면용. 진행률을 steps장으로 끊어 0, 1/steps, 2/steps … 1로 넘긴다.
    public static IObservable<Unit> RunSteps(float seconds, int steps, Action<float> onStep)
    {
        return Run(seconds, progress => onStep?.Invoke(Mathf.Floor(progress * steps) / steps));
    }

    public static IObservable<Unit> Wait(float seconds)
    {
        return Observable.Timer(TimeSpan.FromSeconds(seconds), Scheduler.MainThreadIgnoreTimeScale).AsUnitObservable();
    }

    public static IObservable<Unit> Do(Action action)
    {
        return Observable.Defer(() =>
        {
            action?.Invoke();
            return Observable.ReturnUnit();
        });
    }
}
