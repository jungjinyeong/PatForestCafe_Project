using System;
using UniRx;
using UnityEngine;

namespace Extension
{
    public static class ExtensionRepeat
    {
        // 화면에 보이는 동안 일정한 간격으로 다시 그린다. 남은 시간처럼 계속 바뀌는 값을 보여 주는 화면이 쓴다.
        public static void RepeatWhileActive(this MonoBehaviour owner, float seconds, Action action)
        {
            Observable.Interval(TimeSpan.FromSeconds(seconds), Scheduler.MainThreadIgnoreTimeScale)
                .Where(_ => owner.isActiveAndEnabled)
                .Subscribe(_ => action())
                .AddTo(owner);
        }
    }
}
