using System;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 상단 바: 카페 단계와 경험치, 날짜와 시각, 영업 상태 버튼, 골드. 누르면 아래에 설명 카드가 펼쳐진다.
public class UITopbarInfo : UIHUDBase
{
    private const float REFRESH_SECONDS = 0.2f;

    [Header("Stage")]
    [SerializeField] private UIButtonEx mBtnStage;
    [SerializeField] private TextMeshProUGUI mTextStage;
    [SerializeField] private UIGauge mGaugeExp;

    [Header("Date")]
    [SerializeField] private UIButtonEx mBtnDate;
    [SerializeField] private TextMeshProUGUI mTextDate;
    [SerializeField] private TextMeshProUGUI mTextClock;

    [Header("Business State")]
    [SerializeField] private UIButtonEx mBtnState;
    [SerializeField] private TextMeshProUGUI mTextState;
    [Tooltip("영업 준비 중의 노란 바탕.")]
    [SerializeField] private GameObject mBgReady;
    [Tooltip("영업 중의 초록 바탕.")]
    [SerializeField] private GameObject mBgOpen;
    [Tooltip("정리 중과 마감 뒤의 회색 바탕.")]
    [SerializeField] private GameObject mBgClosed;
    [Tooltip("영업 중에만 보이는, 하루가 지난 만큼 차는 막대.")]
    [SerializeField] private UIGauge mGaugeDay;

    [Header("Gold")]
    [SerializeField] private UIButtonEx mBtnGold;
    [SerializeField] private TextMeshProUGUI mTextGold;

    [SerializeField] private UITopbarCard mCard;

    private static BusinessModel Business => GameInstance.Model.Business;

    public override void Init()
    {
        base.Init();
        mCard.Init();

        mBtnStage.OnSubscribeOnClick(() => ShowCard(mBtnStage, BuildStageCard)).AddTo(this);
        mBtnDate.OnSubscribeOnClick(() => ShowCard(mBtnDate, BuildDateCard)).AddTo(this);
        mBtnState.OnSubscribeOnClick(OnClickState).AddTo(this);
        mBtnGold.OnSubscribeOnClick(ShowGoldCard).AddTo(this);

        // 배치 모드에서는 같은 줄에 배치 버튼이 뜬다.
        GameInstance.Model.Placement.IsEditMode.Where(isEditMode => isEditMode).Subscribe(_ => CloseCard()).AddTo(this);
        // 골드가 바뀌면 바로 보여 주고, 썼을 때는 동전 소리가 난다.
        GameInstance.Model.Item.GetWealth(eMoneyType.Gold).Count.Pairwise().Subscribe(gold =>
        {
            RefreshGold();
            if (gold.Current < gold.Previous)
                GameInstance.Sound.PlayUI(eUISound.Coin);
        }).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
        Refresh();
    }

    public void ShowGoldCard() => ShowCard(mBtnGold, BuildGoldCard);

    public void CloseCard() => mCard.Close();
    public bool IsCardOpen => mCard.IsOpen;

    private void ShowCard(UIButtonEx anchor, Action<WorldCardContent> build) => mCard.Toggle((RectTransform)anchor.transform, build);

    private void OnClickState()
    {
        if (Business.IsOffHours)
        {
            CloseCard();
            GameModeLobby.OnClickBusinessState();
            Refresh();
        }
        else
        {
            ShowCard(mBtnState, BuildStateCard);
        }
    }

    private void Refresh()
    {
        var model = GameInstance.Model;
        mTextStage.SetTextEx(Localize.Format("Topbar_Stage", model.Cafe.Stage.Value));
        mGaugeExp.SetRatio(model.Cafe.ExpRatio);
        mTextDate.SetTextEx(Business.GetDateText());
        mTextClock.SetTextEx(TextFormat.Clock(GameInstance.Time.CurrentHour.Value));

        var state = Business.State.Value;
        mTextState.SetTextEx(Localize.Get("Topbar_State" + state));
        mBgReady.SetActive(state == eBusinessState.Preparing);
        mBgOpen.SetActive(state == eBusinessState.Open);
        mBgClosed.SetActive(state == eBusinessState.Closing || state == eBusinessState.Closed);
        mTextState.color = state == eBusinessState.Preparing ? UIColors.TEXT : UIColors.WHITE;
        mGaugeDay.gameObject.SetActive(state == eBusinessState.Open);
        mGaugeDay.SetRatio(Business.DayRatio);

        RefreshGold();
    }

    private void RefreshGold()
    {
        mTextGold.SetTextEx(GameInstance.Model.Item.Gold.ToString("N0"));
        mTextGold.color = IsShortOfWage ? UIColors.ORANGE_LIGHT : UIColors.WHITE;
    }

    // 오늘 줄 급여보다 골드가 적으면 골드가 주황색이 된다.
    private static bool IsShortOfWage => GameInstance.Model.Item.Gold < WageToPay;
    private static long WageToPay => GameInstance.Model.Staff.GetTodayWage() + GameInstance.Model.Staff.GetUnpaidWage();

    #region 카드

    private static void BuildStageCard(WorldCardContent card)
    {
        var cafe = GameInstance.Model.Cafe;
        var now = cafe.StageRow;
        var next = cafe.NextStageRow;
        card.Title = Localize.Format("Topbar_StageTitle", cafe.Stage.Value);
        if (now == null || next == null)
        {
            card.Status = Localize.Get("Topbar_StageMax");
            return;
        }

        card.Status = Localize.Format("Topbar_StageNext", (next.NeedExp - cafe.Exp.Value).ToString("N0"), next.Tid);
        card.AddLine(Localize.Get("Topbar_OpenSlots"), GetChangeText(now.FarmSlotMax, next.FarmSlotMax));
        card.AddLine(Localize.Get("Topbar_OpenFacility"), GetChangeText(now.FacilityMax, next.FacilityMax));
        card.AddLine(Localize.Get("Topbar_OpenStaff"), GetChangeText(now.StaffMax, next.StaffMax));
    }

    private static string GetChangeText(int from, int to) => Localize.Format("Topbar_Change", from, to);

    private static void BuildDateCard(WorldCardContent card)
    {
        var season = Business.CurrentSeason;
        card.Title = Business.GetDateText();
        card.Status = season != null ? GetSeasonEffectText(season) : string.Empty;
        card.AddLine(Localize.Get("Topbar_NextSeason"), Localize.Format("Topbar_Days", BusinessModel.SeasonDays - Business.GetDayInSeason(Business.Day.Value) + 1));
        card.AddLine(Localize.Get("Topbar_BusinessHours"), $"{TextFormat.Clock(BusinessModel.OpenHour)} ~ {TextFormat.Clock(BusinessModel.CloseHour)}");
    }

    // "판매가가 10% 올라요. 아이스 음료가 인기예요."
    private static string GetSeasonEffectText(SeasonRow season)
    {
        int percent = Mathf.RoundToInt((season.SaleRate - 1f) * 100f);
        string popular = Localize.Get(season.IceDrinkRate > season.HotDrinkRate ? "Topbar_SeasonIce"
            : season.IceDrinkRate < season.HotDrinkRate ? "Topbar_SeasonHot" : "Topbar_SeasonEven");
        return percent > 0 ? $"{Localize.Format("Topbar_SeasonSale", percent)}\n{popular}" : popular;
    }

    private static void BuildStateCard(WorldCardContent card)
    {
        bool isOpen = Business.State.Value == eBusinessState.Open;
        card.Title = Localize.Get(isOpen ? "Topbar_StateOpen" : "Topbar_StateClosing");
        card.Status = isOpen ? Localize.Format("Topbar_CloseAt", TextFormat.Clock(BusinessModel.CloseHour)) : Localize.Get("Topbar_ClosingInfo");
        if (isOpen)
            card.AddLine(Localize.Get("Topbar_TimeLeft"), TextFormat.Seconds((BusinessModel.CloseHour - GameInstance.Time.CurrentHour.Value) / BusinessModel.HoursPerSecond));
        card.AddLine(Localize.Get("Card_GuestCount"), Localize.Format("Common_Person", GameInstance.Spawn.ActiveCount.Value));
        card.AddLine(Localize.Get("Topbar_TodayGuest"), Localize.Format("Common_Person", Business.Today.Visitors));
    }

    private static void BuildGoldCard(WorldCardContent card)
    {
        var staff = GameInstance.Model.Staff;
        card.Title = Localize.Get("Topbar_Gold");
        card.IsWarning = IsShortOfWage;
        card.Status = card.IsWarning ? Localize.Get("Topbar_WageShort") : string.Empty;
        card.AddLine(Localize.Get("Card_TodayGold"), TextFormat.Gold(Business.Today.Gold));
        card.AddLine(Localize.Get("Topbar_TodayWage"), TextFormat.Gold(staff.GetTodayWage()));
        card.AddLine(Localize.Get("Topbar_UnpaidWage"), TextFormat.Gold(staff.GetUnpaidWage()));
    }

    #endregion
}
