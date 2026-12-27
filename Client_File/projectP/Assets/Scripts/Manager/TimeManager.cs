using System.Collections.Generic;
using Sirenix.OdinInspector;
using UniRx;
using UnityEngine;

// 게임 시간. 밭·목장·조리실이 쓰는 누적 실행 시간(PlayTime), 영업 쪽(시계·손님·오븐)이 쓰는 이번 프레임 시간(WorldDelta),
// 화면에 보이는 게임 시각(CurrentHour)을 들고 있다. 기기 시각은 쓰지 않는다. 시간을 앞으로 돌리는 곳은 SimulationManager 하나다.
public class TimeManager : MonoBehaviour, IManager
{
    [Header("Debug")]
    [SerializeField, Range(0f, 20f)] private float mTimeScale = 1f;

    public IReadOnlyReactiveProperty<float> CurrentHour => mCurrentHour;
    private readonly ReactiveProperty<float> mCurrentHour = new ReactiveProperty<float>();

    // 시계를 돌리고 급여를 셀 때 쓰는 정확한 시각. 프레임마다 float으로 더하면 하루에 조금씩 어긋난다.
    public double ExactHour { get; private set; }

    // 게임을 켜 둔 시간의 합(초). 저장된다.
    public double PlayTime { get; private set; }

    // 영업 쪽이 이번 프레임에 쓸 시간(초). 연구·배달 커피머신 화면을 보는 동안은 0이다.
    public float WorldDelta { get; private set; }

    // 연구·커피머신 화면이 열려 영업 쪽이 멈춰 있는지.
    public bool IsBusinessPaused => mPauseOwners.Count > 0;
    private readonly HashSet<object> mPauseOwners = new HashSet<object>();

    // 확인용 배속(치트·플레이 테스트). 평소 1.
    public float TimeScale
    {
        get => mTimeScale;
        set => mTimeScale = Mathf.Max(0f, value);
    }

    public void Init()
    {
        PlayTime = 0;
        WorldDelta = 0f;
        mPauseOwners.Clear();
        SetHour(Balance.PrepHour);
    }

    // 이번 프레임에 흐른 실제 시간을 더한다(SimulationManager만 부른다).
    public void Advance(float dt)
    {
        PlayTime += dt;
        WorldDelta = IsBusinessPaused ? 0f : dt;
    }

    public void RestorePlayTime(double playTime) => PlayTime = System.Math.Max(0, playTime);

    public void SetHour(double hour)
    {
        ExactHour = System.Math.Max(0, System.Math.Min(24, hour));
        mCurrentHour.Value = (float)ExactHour;
    }

    // 화면(owner)이 떠 있는 동안 영업 쪽을 멈춘다. 닫을 때 같은 owner로 푼다.
    public void SetBusinessPaused(object owner, bool isPaused)
    {
        if (isPaused)
            mPauseOwners.Add(owner);
        else
            mPauseOwners.Remove(owner);
    }

    [HorizontalGroup("TimeButtons"), Button("정오 12:00")]
    private void SetNoon() => SetHour(12f);

    [HorizontalGroup("TimeButtons"), Button("저녁 18:00")]
    private void SetDusk() => SetHour(18f);

    [HorizontalGroup("TimeButtons"), Button("마감 직전 20:50")]
    private void SetAlmostClosed() => SetHour(20.83f);

    public void Subscribe() { }
    public void Clear() => mPauseOwners.Clear();
    public void Destory() => mCurrentHour.Dispose();
}
