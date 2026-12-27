using CTable;
using Extension;
using UniRx;
using UnityEngine;

// 직원을 보내는 곳. 숫자로 저장되므로 값을 바꾸지 않는다(새 자리는 비어 있는 번호에 더한다).
public enum eStaffPost
{
    Rest = 0,
    Farm12 = 11,
    Farm34 = 12,
    Farm56 = 13,
    Ranch12 = 21,
    Ranch34 = 22,
    Ranch56 = 23,
    Kitchen1 = 31,
    Kitchen2 = 32,
    Kitchen3 = 33,
}

// 채용한 직원 한 명. 이력서 후보(Staff.csv)는 사람마다 한 줄이라 Tid가 곧 직원 번호다.
public class StaffData
{
    private const string PORTRAIT_ATLAS = "PortraitAtlas";

    public StaffRow Row { get; }
    public int Tid => Row.Tid;
    public string Name => Row.Name;
    public eStaffJob Job => Row.WishJob;

    public readonly ReactiveProperty<int> Level = new ReactiveProperty<int>(1);
    public readonly ReactiveProperty<eStaffPost> Post = new ReactiveProperty<eStaffPost>(eStaffPost.Rest);

    // 하던 작업을 마친 뒤 옮길 곳("이동 예정"). null이면 예정 없음.
    public readonly ReactiveProperty<eStaffPost?> PendingPost = new ReactiveProperty<eStaffPost?>(null);

    // 오늘 배정된 상태로 지난 게임 시간(영업 중만)과 그동안 번 급여. 레벨이 오르면 그 뒤의 시간만 새 시급으로 센다.
    public double WorkedHours;
    public double EarnedWage;
    // 지난 정산에서 다 주지 못한 급여.
    public long UnpaidWage;

    public long WagePerHour => GameInstance.Table.Get<StaffLevelRow>(Level.Value)?.Wage ?? 0;
    public long TodayWage => (long)System.Math.Round(EarnedWage);

    public Sprite Portrait => GetPortrait(Row);

    // 직원·이력서에 쓰는 얼굴 그림(PortraitAtlas의 staff_{Look}).
    public static Sprite GetPortrait(StaffRow row) => row != null ? ExtensionUI.GetAtlasSprite(PORTRAIT_ATLAS, "staff_" + row.Look) : null;

    public StaffData(StaffRow row, int level)
    {
        Row = row;
        Level.Value = level < 1 ? 1 : level;
    }

    public void Dispose()
    {
        Level.Dispose();
        Post.Dispose();
        PendingPost.Dispose();
    }
}

// 냥력사무소에 쌓인 이력서 한 장.
public class ResumeData
{
    public int Tid;
    public int Level = 1;

    public StaffRow Row => GameInstance.Table.Get<StaffRow>(Tid);
    public long WagePerHour => GameInstance.Table.Get<StaffLevelRow>(Level)?.Wage ?? 0;
}

// 마감 때 낸 급여(정산 영수증 한 줄씩).
public class WageLine
{
    public string Name;
    // 오늘 일한 게임 시간.
    public float Hours;
    public long Wage;
}

public class WageResult
{
    public readonly System.Collections.Generic.List<WageLine> Lines = new System.Collections.Generic.List<WageLine>();
    // 지난번에 못 준 급여.
    public long CarriedIn;
    // 이번에 낸 금액과 다음으로 넘긴 금액.
    public long Paid;
    public long CarriedOut;
}
