using System;
using UniRx;
using UnityEngine;

// 카드·창·패널이 열릴 때의 움직임. 아래에서 세 장으로 끊어 올라온다.
// setOffset에는 제자리에서 벗어난 높이가 온다(아래면 음수, 다 올라오면 0).
public static class UIMotion
{
    private const int RISE_STEPS = 3;

    public static IObservable<Unit> RiseCard(Action<float> setOffset) => Rise(setOffset, 10f, 0.18f);

    public static IObservable<Unit> RisePanel(Action<float> setOffset) => Rise(setOffset, 9f, 0.15f);

    private static IObservable<Unit> Rise(Action<float> setOffset, float distance, float seconds) =>
        RxTween.RunSteps(seconds, RISE_STEPS, step => setOffset(-Mathf.Round(distance * (1f - step))));
}
