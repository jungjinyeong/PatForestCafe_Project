using System;
using UniRx;

public enum eBusinessState
{
    Preparing,  // 영업 준비 — 새 날 개점 전. 시계 정지, 가구 배치 가능, [영업 시작]으로 영업 중이 된다. 새 게임은 여기서 시작한다.
    Open,       // 영업 중 — 손님 입장
    Closing,    // 마감 중 — 새 손님 입장 중단, 남은 손님 퇴장 대기
    Closed,     // 영업 종료 — 정산 완료(정산 팝업). 시계 정지, 가구 배치 가능. 정산 [확인] → 다음 날 영업 준비
}

// 영업 종료 중(Closed)에 생긴 통계(배달 매출·경험치 등)를 다음 날로 넘기기 위한 묶음. 세이브에도 그대로 쓴다.
[Serializable]
public class BusinessStats
{
    public int Gold;
    public int DessertSold;
    public int DrinkSold;
    public int Delivered;
    public int Visitors;
    public int Exp;
}

// 하루 영업 상태 + 일차 + 오늘 통계(정산 팝업용).
// 하루 길이·개점/마감 시각·마감 대기 제한은 GameTime.csv(CTable.GameTimeRow, Tid 1)에서 읽는다.
// 영업 종료(Closed)·영업 준비(Preparing)는 세이브한다 — 정산만 보고 종료해도 재실행 시 같은 날을 다시 영업하지 않는다.
// 가구 배치는 영업 상태와 상관없이 언제나 할 수 있다(2026-12 — 영업 중 배치 허용, 이용 중인 손님은 가구를 따라 이동).
// 마감 중(Closing)도 세이브한다 — 재실행하면 마감 중으로 복원돼 곧바로 마감·정산으로 이어진다(영업 중으로 되돌리면 자동 마감이 다시 걸리지 않음).
public partial class BusinessModel : IModelBase
{
    public const int GAME_TIME_TID = 1;

    // 테이블이 없거나 값이 비었을 때의 기본값.
    private const float DEFAULT_DAY_DURATION_SECONDS = 120f;
    private const int DEFAULT_OPEN_HOUR = 8;
    private const int DEFAULT_CLOSE_HOUR = 22;
    private const float DEFAULT_CLOSING_TIMEOUT_SECONDS = 60f;
    private const int DEFAULT_SEASON_DAYS = 28;

    public static CTable.GameTimeRow GameTimeRow => GameInstance.Table?.Get<CTable.GameTimeRow>(GAME_TIME_TID);

    public static float DayDurationSeconds => GameTimeRow != null && GameTimeRow.DayDurationSeconds > 0f ? GameTimeRow.DayDurationSeconds : DEFAULT_DAY_DURATION_SECONDS;
    public static int OpenHour => GameTimeRow != null ? UnityEngine.Mathf.Clamp(GameTimeRow.OpenHour, 0, 23) : DEFAULT_OPEN_HOUR;
    public static int CloseHour => GameTimeRow != null && GameTimeRow.CloseHour > 0 ? UnityEngine.Mathf.Clamp(GameTimeRow.CloseHour, 1, 24) : DEFAULT_CLOSE_HOUR;
    public static float ClosingTimeoutSeconds => GameTimeRow != null && GameTimeRow.ClosingTimeoutSeconds > 0f ? GameTimeRow.ClosingTimeoutSeconds : DEFAULT_CLOSING_TIMEOUT_SECONDS;
    public static int SeasonDays => GameTimeRow != null && GameTimeRow.SeasonDays > 0 ? GameTimeRow.SeasonDays : DEFAULT_SEASON_DAYS;

    public IReadOnlyReactiveProperty<eBusinessState> State => mState;
    private readonly ReactiveProperty<eBusinessState> mState = new ReactiveProperty<eBusinessState>(eBusinessState.Preparing);

    // 영업 외 시간인지 — 영업 정산 후(Closed) ~ 영업 시작 전(Preparing). 탑바 [영업 시작] 버튼·언어 변경 가능 여부에 쓴다.
    public bool IsOffHours => mState.Value == eBusinessState.Closed || mState.Value == eBusinessState.Preparing;

    public IReadOnlyReactiveProperty<int> Day => mDay;
    private readonly ReactiveProperty<int> mDay = new ReactiveProperty<int>(1);

    public IReadOnlyReactiveProperty<int> TodayGold => mTodayGold;
    private readonly ReactiveProperty<int> mTodayGold = new ReactiveProperty<int>(0);

    public IReadOnlyReactiveProperty<int> TodayDessertSold => mTodayDessertSold;
    private readonly ReactiveProperty<int> mTodayDessertSold = new ReactiveProperty<int>(0);

    public IReadOnlyReactiveProperty<int> TodayDrinkSold => mTodayDrinkSold;
    private readonly ReactiveProperty<int> mTodayDrinkSold = new ReactiveProperty<int>(0);

    public IReadOnlyReactiveProperty<int> TodayDelivered => mTodayDelivered;
    private readonly ReactiveProperty<int> mTodayDelivered = new ReactiveProperty<int>(0);

    public IReadOnlyReactiveProperty<int> TodayVisitors => mTodayVisitors;
    private readonly ReactiveProperty<int> mTodayVisitors = new ReactiveProperty<int>(0);

    public IReadOnlyReactiveProperty<int> TodayExp => mTodayExp;
    private readonly ReactiveProperty<int> mTodayExp = new ReactiveProperty<int>(0);

    // 영업 종료 중에 쌓인 통계. [다음 날 영업 시작] 때 오늘 통계로 옮긴다(이미 끝난 정산에 섞이거나 사라지지 않도록).
    public BusinessStats NextDayStats => mNextDayStats;
    private BusinessStats mNextDayStats = new BusinessStats();

    public void Init() { }

    public void Dispose()
    {
        mState.Value = eBusinessState.Preparing;
        mDay.Value = 1;
        ResetTodayStats();
        mNextDayStats = new BusinessStats();
    }
}
