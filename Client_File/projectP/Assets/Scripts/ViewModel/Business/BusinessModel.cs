using System;
using System.Collections.Generic;
using UniRx;

public enum eBusinessState
{
    Preparing,  // 영업 준비 — 08:00에 멈춰 있음. 진열과 배치를 하고 [영업 시작]을 누르면 09:00 영업 중
    Open,       // 영업 중 — 시계가 가고 손님이 들어온다
    Closing,    // 마감 — 21:00. 새 손님을 받지 않고 남은 손님이 모두 나가면 정산으로
    Closed,     // 정산 — 급여를 내고 영수증을 보여 준다. [다음 날 준비]를 누르면 영업 준비
}

// 하루 통계(정산 영수증·알림 패널의 오늘 판매). 세이브에도 그대로 쓴다.
[Serializable]
public class BusinessStats
{
    public int Gold;
    public int DessertSold;
    public int DrinkSold;
    public int Delivered;
    public int Visitors;
    public int Exp;
    // 항목별 매출(영수증 줄).
    public int DrinkGold;
    public int BreadGold;
    public int TerraceGold;
    public int DeliveryGold;
}

[Serializable]
public class SoldCountEntry
{
    public int Tid;
    public int Count;
}

// 하루 영업 상태 + 날짜 + 오늘 통계. 하루 길이·개점·마감 시각은 GameTime.csv(Tid 1)에서 읽는다.
// 영업 시계(게임 시각)는 TimeManager.CurrentHour가 들고 있고, 영업 중에만 Tick이 앞으로 돌린다.
public partial class BusinessModel : IModelBase
{
    public const int GAME_TIME_TID = 1;

    // 테이블이 없거나 값이 비었을 때의 기본값.
    private const float DEFAULT_DAY_DURATION_SECONDS = 720f;
    private const int DEFAULT_OPEN_HOUR = 9;
    private const int DEFAULT_CLOSE_HOUR = 21;
    private const int DEFAULT_SEASON_DAYS = 28;

    public static CTable.GameTimeRow GameTimeRow => GameInstance.Table?.Get<CTable.GameTimeRow>(GAME_TIME_TID);

    public static float DayDurationSeconds => GameTimeRow != null && GameTimeRow.DayDurationSeconds > 0f ? GameTimeRow.DayDurationSeconds : DEFAULT_DAY_DURATION_SECONDS;
    public static int OpenHour => GameTimeRow != null ? UnityEngine.Mathf.Clamp(GameTimeRow.OpenHour, 0, 23) : DEFAULT_OPEN_HOUR;
    public static int CloseHour => GameTimeRow != null && GameTimeRow.CloseHour > 0 ? UnityEngine.Mathf.Clamp(GameTimeRow.CloseHour, 1, 24) : DEFAULT_CLOSE_HOUR;
    public static int SeasonDays => GameTimeRow != null && GameTimeRow.SeasonDays > 0 ? GameTimeRow.SeasonDays : DEFAULT_SEASON_DAYS;
    // 실제 1초에 흐르는 게임 시간.
    public static float HoursPerSecond => 24f / DayDurationSeconds;

    public IReadOnlyReactiveProperty<eBusinessState> State => mState;
    private readonly ReactiveProperty<eBusinessState> mState = new ReactiveProperty<eBusinessState>(eBusinessState.Preparing);

    // 영업 외 시간인지(정산 중 ~ 영업 시작 전). 언어 변경 가능 여부에 쓴다.
    public bool IsOffHours => mState.Value == eBusinessState.Closed || mState.Value == eBusinessState.Preparing;

    public IReadOnlyReactiveProperty<int> Day => mDay;
    private readonly ReactiveProperty<int> mDay = new ReactiveProperty<int>(1);

    // 오늘 통계. 바뀔 때마다 StatsChanged를 낸다.
    public BusinessStats Today => mToday;
    private BusinessStats mToday = new BusinessStats();
    public IObservable<Unit> StatsChanged => mStatsChanged;
    private readonly Subject<Unit> mStatsChanged = new Subject<Unit>();

    // 메뉴별 오늘 판매 수(소식지 인기 음료)와 처음부터 판매한 수(책장).
    private readonly Dictionary<int, int> mTodaySold = new Dictionary<int, int>();
    private readonly Dictionary<int, int> mTotalSold = new Dictionary<int, int>();
    public IReadOnlyDictionary<int, int> TodaySold => mTodaySold;

    // 어제 가장 많이 팔린 음료(소식지 1쪽). 없으면 0.
    public int YesterdayTopDrinkTid { get; private set; }

    // 마지막 정산의 급여 내역. 정산 상태에서만 의미가 있다.
    public WageResult LastWage { get; private set; }

    // 손님이 들어올 때까지 쌓인 양(1 이상이면 한 명 입장).
    private float mGuestCharge;
    // 다음 배달 요청까지 지난 게임 시간.
    private float mOrderHours;

    // 손님 한 명이 들어올 차례(SpawnManager가 받아 내보낸다).
    public IObservable<Unit> GuestArrived => mGuestArrived;
    private readonly Subject<Unit> mGuestArrived = new Subject<Unit>();

    public void Init() { }

    public void Dispose()
    {
        mState.Dispose();
        mDay.Dispose();
        mStatsChanged.Dispose();
        mGuestArrived.Dispose();
        mTodaySold.Clear();
        mTotalSold.Clear();
    }
}
