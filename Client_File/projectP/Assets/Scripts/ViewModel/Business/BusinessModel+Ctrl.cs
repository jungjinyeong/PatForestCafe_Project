using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;
using UnityEngine;

public partial class BusinessModel
{
    #region 하루 흐름

    // 영업 중일 때만 부른다. dt = 이번 갱신에 흐른 실제 시간(초). 연구·커피머신 화면에서는 0이라 아무 일도 없다.
    public void Tick(float dt)
    {
        if (mState.Value != eBusinessState.Open || dt <= 0f)
            return;

        double hours = (double)dt * HoursPerSecond;
        double left = CloseHour - GameInstance.Time.ExactHour;
        bool isClosingTime = hours >= left;
        if (isClosingTime)
            hours = System.Math.Max(0, left);

        GameInstance.Time.SetHour(GameInstance.Time.ExactHour + hours);
        GameInstance.Model.Staff.AddWorkedHours(hours);

        TickGuests((float)hours);
        TickOrders((float)hours);

        if (isClosingTime)
            mState.Value = eBusinessState.Closing;
    }

    private void TickGuests(float hours)
    {
        mGuestCharge += hours * (GameInstance.Model.Cafe.StageRow?.GuestPerHour ?? 2.5f);
        while (mGuestCharge >= 1f)
        {
            mGuestCharge -= 1f;
            mGuestArrived.OnNext(Unit.Default);
        }
    }

    private void TickOrders(float hours)
    {
        mOrderHours += hours;
        while (mOrderHours >= Balance.OrderIntervalHours)
        {
            mOrderHours -= Balance.OrderIntervalHours;
            GameInstance.Model.Delivery.TryAddRequest();
        }
    }

    // 영업 준비 → 영업 중. 시각을 개점 시각으로 맞춘다.
    public bool OpenBusiness()
    {
        if (mState.Value != eBusinessState.Preparing)
            return false;

        GameInstance.Time.SetHour(OpenHour);
        // 문을 열자마자 첫 손님이 들어온다.
        mGuestCharge = 1f;
        mState.Value = eBusinessState.Open;
        GameInstance.Save.RequestSave();
        return true;
    }

    // 마감 → 정산(남은 손님이 모두 나간 뒤). 급여를 낸다.
    public bool CompleteClose()
    {
        if (mState.Value != eBusinessState.Closing)
            return false;

        GameInstance.Model.Delivery.FinishDay();
        LastWage = GameInstance.Model.Staff.PayWages();
        mState.Value = eBusinessState.Closed;
        GameInstance.Save.RequestSave();
        return true;
    }

    // 정산 → 다음 날 영업 준비(08:00). 날씨·소식지·이력서가 새로 온다.
    public bool StartNextDay()
    {
        if (mState.Value != eBusinessState.Closed)
            return false;

        YesterdayTopDrinkTid = GetTopDrink();
        mDay.Value++;
        mTodaySold.Clear();
        SetToday(null);
        GameInstance.Model.Terrace.ResetToday();
        GameInstance.Model.Village.OnNextDay();
        GameInstance.Model.Staff.ReceiveMorningResumes();
        GameInstance.Time.SetHour(Balance.PrepHour);
        mState.Value = eBusinessState.Preparing;
        GameInstance.Save.RequestSave();
        return true;
    }

    // 영업이 얼마나 지났는지(0~1).
    public float DayRatio => Mathf.Clamp01((GameInstance.Time.CurrentHour.Value - OpenHour) / Mathf.Max(1, CloseHour - OpenHour));

    #endregion

    #region 판매 기록

    // 판매가 = 메뉴 가격 × 계절 배율(Season.csv). 골드·경험치·기록을 한 번에 처리하고 받은 골드를 돌려준다.
    public int SellDrink(int drinkTid)
    {
        int gold = GetSalePrice(drinkTid);
        GameInstance.Model.Item.AddGold(gold);
        mToday.DrinkSold++;
        mToday.DrinkGold += gold;
        mToday.Gold += gold;
        AddSold(drinkTid, 1);
        GameInstance.Model.Cafe.AddExp(Balance.ExpPerDrink);
        NotifyStats();
        return gold;
    }

    public int SellBread(int breadTid)
    {
        int gold = GetSalePrice(breadTid);
        GameInstance.Model.Item.AddGold(gold);
        mToday.DessertSold++;
        mToday.BreadGold += gold;
        mToday.Gold += gold;
        AddSold(breadTid, 1);
        GameInstance.Model.Cafe.AddExp(Balance.ExpPerBread);
        NotifyStats();
        return gold;
    }

    // 자판기·포장마차 매출.
    public void RecordTerraceSale(int gold)
    {
        GameInstance.Model.Item.AddGold(gold);
        mToday.TerraceGold += gold;
        mToday.Gold += gold;
        NotifyStats();
    }

    public void RecordDelivery(int gold)
    {
        GameInstance.Model.Item.AddGold(gold);
        mToday.Delivered++;
        mToday.DeliveryGold += gold;
        mToday.Gold += gold;
        NotifyStats();
    }

    public void RecordVisitor()
    {
        mToday.Visitors++;
        NotifyStats();
    }

    public void RecordExp(int amount)
    {
        mToday.Exp += Mathf.Max(0, amount);
        NotifyStats();
    }

    public int GetSalePrice(int menuTid)
    {
        var row = GameInstance.Table.Get<MenuItemRow>(menuTid);
        return row != null ? ApplySaleRate((int)row.Price) : 0;
    }

    public int GetTotalSold(int tid) => mTotalSold.TryGetValue(tid, out int count) ? count : 0;

    // 오늘 가장 많이 팔린 음료. 아직 없으면 0.
    public int GetTopDrink()
    {
        int top = 0, best = 0;
        foreach (var pair in mTodaySold)
        {
            if (pair.Value > best && GameInstance.Model.Drink.Get(pair.Key) != null)
            {
                top = pair.Key;
                best = pair.Value;
            }
        }
        return top;
    }

    private void AddSold(int tid, int count)
    {
        mTodaySold.TryGetValue(tid, out int today);
        mTodaySold[tid] = today + count;
        mTotalSold.TryGetValue(tid, out int total);
        mTotalSold[tid] = total + count;
    }

    private void NotifyStats() => mStatsChanged.OnNext(Unit.Default);

    private void SetToday(BusinessStats stats)
    {
        mToday = stats ?? new BusinessStats();
        NotifyStats();
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        data.BusinessDay = mDay.Value;
        data.BusinessState = (int)mState.Value;
        data.TodayStats = mToday;
        data.GuestCharge = mGuestCharge;
        data.OrderHours = mOrderHours;
        data.YesterdayTopDrinkTid = YesterdayTopDrinkTid;
        data.TodaySold.AddRange(mTodaySold.Select(p => new SoldCountEntry { Tid = p.Key, Count = p.Value }));
        data.TotalSold.AddRange(mTotalSold.Select(p => new SoldCountEntry { Tid = p.Key, Count = p.Value }));
        if (mState.Value == eBusinessState.Closed && LastWage != null)
        {
            data.LastWagePaid = LastWage.Paid;
            data.LastWageCarriedIn = LastWage.CarriedIn;
            data.LastWageCarriedOut = LastWage.CarriedOut;
            foreach (var line in LastWage.Lines)
                data.LastWageLines.Add(new WageLineSaveEntry { Name = line.Name, Hours = line.Hours, Wage = line.Wage });
        }
    }

    public void ReadSave(SaveData data)
    {
        mDay.Value = Mathf.Max(1, data.BusinessDay);
        SetToday(data.TodayStats);
        mGuestCharge = Mathf.Max(0f, data.GuestCharge);
        mOrderHours = Mathf.Max(0f, data.OrderHours);
        YesterdayTopDrinkTid = data.YesterdayTopDrinkTid;
        foreach (var entry in data.TodaySold)
            mTodaySold[entry.Tid] = entry.Count;
        foreach (var entry in data.TotalSold)
            mTotalSold[entry.Tid] = entry.Count;

        LastWage = new WageResult { Paid = data.LastWagePaid, CarriedIn = data.LastWageCarriedIn, CarriedOut = data.LastWageCarriedOut };
        foreach (var line in data.LastWageLines)
            LastWage.Lines.Add(new WageLine { Name = line.Name, Hours = line.Hours, Wage = line.Wage });

        var state = (eBusinessState)Mathf.Clamp(data.BusinessState, 0, (int)eBusinessState.Closed);
        // 시각은 정해진 범위로 맞춘다(준비 = 08:00, 마감·정산 = 21:00, 영업 중 = 저장한 시각).
        double hour = state == eBusinessState.Preparing ? Balance.PrepHour
            : state == eBusinessState.Open ? System.Math.Max(OpenHour, System.Math.Min(CloseHour, data.ClockHour))
            : CloseHour;
        GameInstance.Time.SetHour(hour);
        mState.Value = state;
    }

    #endregion

    #region 계절

    // Season.csv 행을 Tid 순서대로 돌린다(봄 → 여름 → 가을 → 겨울 → 봄 …). 한 계절은 GameTime.csv SeasonDays일.
    private List<SeasonRow> mSeasons;

    private List<SeasonRow> Seasons
    {
        get
        {
            if (mSeasons == null)
            {
                var table = GameInstance.Table?.GetTable<SeasonRow>();
                mSeasons = table != null ? table.All.Values.OrderBy(r => r.Tid).ToList() : new List<SeasonRow>();
            }
            return mSeasons;
        }
    }

    public SeasonRow CurrentSeason => GetSeason(mDay.Value);

    // 테이블이 비어 있으면 null(효과 배율 1, 이름 없이 일차만 표시).
    public SeasonRow GetSeason(int day)
    {
        if (Seasons.Count == 0) return null;
        return Seasons[(Mathf.Max(1, day) - 1) / SeasonDays % Seasons.Count];
    }

    public int GetDayInSeason(int day) => (Mathf.Max(1, day) - 1) % SeasonDays + 1;

    // "봄 3일" (계절 테이블이 없으면 "3일차")
    public string GetDateText() => GetDateText(mDay.Value);

    public string GetDateText(int day)
    {
        var season = GetSeason(day);
        return season != null ? Localize.Format("Lobby_DateText", season.Name, GetDayInSeason(day)) : Localize.Format("Lobby_DayCount", day);
    }

    public bool IsSeasonFirstDay(int day) => GetDayInSeason(day) == 1;

    // 매장 판매(빵·음료) 가격 배율.
    public float GetSaleRate()
    {
        var season = CurrentSeason;
        return season != null && season.SaleRate > 0f ? season.SaleRate : 1f;
    }

    public int ApplySaleRate(int gold) => Mathf.RoundToInt(gold * GetSaleRate());

    // ICE·HOT 주문 비율 배율. 손님 수는 바뀌지 않는다.
    public float GetDrinkPopularityRate(eDrinkTempType temp)
    {
        var season = CurrentSeason;
        if (season == null) return 1f;

        float rate = temp == eDrinkTempType.Ice ? season.IceDrinkRate : season.HotDrinkRate;
        return rate > 0f ? rate : 1f;
    }

    #endregion
}
