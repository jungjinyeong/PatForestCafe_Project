using UnityEngine;

// 게임을 앞으로 돌리는 곳. 매 프레임 같은 순서로 계산해야 같은 순간에 끝난 일의 결과가 항상 같다:
// 수확 → 가공 → 영업(시계·손님·오븐·진열·새 배달 요청) → 리뷰·문자 → 알림 → 자동 저장.
// 밭·목장·조리실은 게임을 켜 둔 동안 언제나, 영업 쪽은 영업 중이고 연구·커피머신 화면이 아닐 때만 나아간다.
public class SimulationManager : MonoBehaviour, IManager
{
    // 한 번에 계산할 수 있는 최대 시간(초). 기기 절전에서 돌아왔을 때 잔 시간이 한꺼번에 흐르지 않게 막는다.
    private const float MAX_STEP = 1f;

    private bool mIsRunning;

    public void Init()
    {
        GameInstance.Model.Alert.Bind();
        GameInstance.Model.Oven.RefreshIdleStates();
        mIsRunning = true;
    }

    private void Update()
    {
        if (mIsRunning)
            Step(Mathf.Min(Time.unscaledDeltaTime, MAX_STEP) * GameInstance.Time.TimeScale);
    }

    // 치트·테스트에서 시간을 건너뛸 때도 쓴다(MAX_STEP보다 큰 값도 된다).
    public void Step(float dt)
    {
        var model = GameInstance.Model;
        if (dt <= 0f || model == null || model.Business == null)
            return;

        GameInstance.Time.Advance(dt);

        model.Farm.Tick(dt);
        model.Kitchen.Tick(dt);
        model.Staff.Tick();

        if (model.Business.State.Value == eBusinessState.Open)
        {
            model.Business.Tick(GameInstance.Time.WorldDelta);
            if (GameInstance.Time.WorldDelta > 0f)
                model.Oven.Tick(GameInstance.Time.WorldDelta);
        }
        else
        {
            model.Oven.RefreshIdleStates();
        }
        model.Stand.Fill();

        model.Delivery.Tick();
        model.Chat.Tick(dt);
        model.Alert.Tick(dt);
        GameInstance.Save.Tick(dt);
    }

    public void Subscribe() { }
    public void Clear() => mIsRunning = false;
    public void Destory() => mIsRunning = false;
}
