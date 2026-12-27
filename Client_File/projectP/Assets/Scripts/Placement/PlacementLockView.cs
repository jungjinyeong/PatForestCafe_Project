using System;
using UniRx;
using UnityEngine;

// 배치 모드인 동안 지금 옮길 수 없는 가구(굽는 중인 오븐, 손님이 쓰는 좌석)를 흐리게 보인다.
// 손님이 일어나거나 오븐이 끝나면 따라 바뀌도록 짧은 간격으로 다시 본다.
// UIRootLobby.Init()에서 AddComponent 후 Init()을 호출한다(GameInstance 의존 초기화 규칙).
public class PlacementLockView : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;

    public void Init()
    {
        var placement = GameInstance.Model.Placement;

        placement.IsEditMode
            .Skip(1)
            .Subscribe(Refresh)
            .AddTo(this);

        Observable.Interval(TimeSpan.FromSeconds(REFRESH_SECONDS), Scheduler.MainThreadIgnoreTimeScale)
            .Where(_ => placement.IsEditMode.Value)
            .Subscribe(_ => Refresh(true))
            .AddTo(this);
    }

    private static void Refresh(bool isEditMode)
    {
        foreach (var placeable in PlaceableObject.GetAllPlaced())
            placeable.SetMoveLocked(isEditMode && GameInstance.Model.Placement.GetMoveLockReason(placeable) != null);
    }
}
