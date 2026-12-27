using System;
using System.Collections.Generic;
using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 마감 정산 영수증(프리팹 UI_Popup_Settlement). 마지막 손님이 나가고 급여를 낸 뒤 저절로 열리며, 한 줄씩 인쇄된다.
// 보는 동안 오른쪽 아이콘 줄은 눌리지 않는다. [가게 둘러보기]로 닫으면 상단 바의 상태 버튼으로 다시 연다.
public class UIPopupSettlement : UIWndBase, IUIParam<UIPopupSettlement.Param>
{
    public struct Param { }

    private const float PRINT_SECONDS = 0.35f;

    [SerializeField] private TextMeshProUGUI mTextDate;

    [Header("Line")]
    [Tooltip("매출 줄.")]
    [SerializeField] private UIInfoRow mSaleTemplate;
    [Tooltip("누르면 직원별 금액을 펼친다.")]
    [SerializeField] private UIInfoRow mRowWage;
    [SerializeField] private UIInfoRow mPersonTemplate;
    [Tooltip("어제까지 밀렸던 급여.")]
    [SerializeField] private UIInfoRow mRowCarriedIn;
    [Tooltip("골드가 모자라 다음 날로 넘어가는 급여.")]
    [SerializeField] private UIInfoRow mRowCarriedOut;
    [SerializeField] private UIInfoRow mRowNet;

    [Header("Tip")]
    [SerializeField] private UIButtonEx mBtnTip;
    [SerializeField] private TextMeshProUGUI mTextTip;

    [Header("Button")]
    [SerializeField] private GameObject mButtonRoot;
    [SerializeField] private UIButtonEx mBtnLook;
    [SerializeField] private UIButtonEx mBtnNextDay;
    [Tooltip("인쇄 연출을 건너뛰는 버튼(영수증과 바깥).")]
    [SerializeField] private UIButtonEx mBtnSkip;

    private readonly SerialDisposable mPrinting = new SerialDisposable();
    private readonly List<GameObject> mPrintLines = new List<GameObject>();
    private UITemplateList<UIInfoRow> mSales;
    private UITemplateList<UIInfoRow> mPersons;
    private AlertData mProblem;
    private bool mIsWageOpen;
    // 이미 인쇄를 본 날. 같은 날 다시 열면 바로 다 보인다.
    private int mPrintedDay;

    public override eUIType GetUIType() => eUIType.PopupSettlement;

    public override void Init()
    {
        base.Init();
        mSales = new UITemplateList<UIInfoRow>(mSaleTemplate);
        mPersons = new UITemplateList<UIInfoRow>(mPersonTemplate);
        mBtnTip.OnSubscribeOnClick(OnClickTip).AddTo(this);
        mBtnLook.OnSubscribeOnClick(SelfClose).AddTo(this);
        mBtnNextDay.OnSubscribeOnClick(GameModeLobby.PrepareNextDay).AddTo(this);
        mBtnSkip.OnSubscribeOnClick(ShowAll).AddTo(this);
        mPrinting.AddTo(this);
    }

    public void Set(Param param) { }

    public override void Open()
    {
        base.Open();
        GameInstance.UI.HudController.SetTopbarVisible(false);
        mIsWageOpen = false;
        mProblem = GameInstance.Model.Alert.GetLongestProblem();
        Refresh();

        int day = GameInstance.Model.Business.Day.Value;
        if (mPrintedDay == day)
            ShowAll();
        else
            Print();
        mPrintedDay = day;
    }

    private void OnDisable()
    {
        mPrinting.Disposable = null;
        // 게임을 끄는 중에는 매니저가 먼저 없어질 수 있다.
        if (GameInstance.UI != null)
            GameInstance.UI.HudController.SetTopbarVisible(true);
    }

    protected override void OnLanguageChanged()
    {
        Refresh();
        ShowAll();
    }

    #region 내용

    private void Refresh()
    {
        var business = GameInstance.Model.Business;
        var today = business.Today;
        var wage = business.LastWage ?? new WageResult();
        mTextDate.SetTextEx(Localize.Format("Settle_Date", business.GetDateText()));

        // 판 것이 없는 항목은 적지 않는다.
        var sales = new List<(string label, int gold)>();
        AddSale(sales, today.DrinkGold, Localize.Format("Settle_Drink", today.DrinkSold));
        AddSale(sales, today.BreadGold, Localize.Format("Settle_Bread", today.DessertSold));
        AddSale(sales, today.TerraceGold, Localize.Get("Settle_Terrace"));
        AddSale(sales, today.DeliveryGold, Localize.Format("Settle_Delivery", today.Delivered));
        if (sales.Count == 0)
            sales.Add((Localize.Get("Settle_NoSale"), 0));
        mSales.Show(sales, (row, sale) => row.Set(sale.label, GetSignedGold(sale.gold)));

        float hours = wage.Lines.Sum(l => l.Hours);
        mRowWage.Set(Localize.Format("Settle_Wage", wage.Lines.Count, Mathf.RoundToInt(hours)), GetSignedGold(-wage.Paid), UIColors.WARN, wage.Lines.Count > 0 ? ToggleWage : (Action)null);
        mPersons.Show(mIsWageOpen ? wage.Lines : new List<WageLine>(), (row, line) =>
            row.Set(Localize.Format("Settle_Person", line.Name, Mathf.RoundToInt(line.Hours)), TextFormat.Gold(line.Wage), UIColors.MUTED));
        mRowCarriedIn.Set(Localize.Get("Settle_CarriedIn"), TextFormat.Gold(wage.CarriedIn), UIColors.MUTED);
        mRowCarriedOut.Set(Localize.Get("Settle_CarriedOut"), TextFormat.Gold(wage.CarriedOut), UIColors.ORANGE);

        long net = today.Gold - wage.Paid;
        mRowNet.Set(Localize.Get("Settle_Net"), GetSignedGold(net), net >= 0 ? UIColors.GOOD : UIColors.ORANGE);
        if (mProblem != null)
            mTextTip.SetTextEx(GetTipText(mProblem));

        mPrintLines.Clear();
        for (int i = 0; i < sales.Count; i++)
            mPrintLines.Add(mSales[i].gameObject);
        mPrintLines.Add(mRowWage.gameObject);
        if (wage.CarriedIn > 0)
            mPrintLines.Add(mRowCarriedIn.gameObject);
        if (wage.CarriedOut > 0)
            mPrintLines.Add(mRowCarriedOut.gameObject);
        mPrintLines.Add(mRowNet.gameObject);
        if (mProblem != null)
            mPrintLines.Add(mBtnTip.gameObject);
        mPrintLines.Add(mButtonRoot);
        foreach (var line in new[] { mRowCarriedIn.gameObject, mRowCarriedOut.gameObject, mBtnTip.gameObject })
        {
            if (!mPrintLines.Contains(line))
                line.SetActive(false);
        }
    }

    private static void AddSale(List<(string label, int gold)> sales, int gold, string label)
    {
        if (gold > 0)
            sales.Add((label, gold));
    }

    private static string GetSignedGold(long gold) => gold == 0 ? TextFormat.Gold(0) : $"{(gold > 0 ? "+" : "-")}{TextFormat.Gold(Math.Abs(gold))}";

    // 왜 멈췄는지와 어디를 보면 되는지 한 줄.
    private static string GetTipText(AlertData problem) => Localize.Format("Settle_Tip" + problem.Type,
        problem.Type == eAlertType.NoStaff ? StaffModel.GetPostName((eStaffPost)problem.Key) : GameInstance.Model.Storage.GetName(problem.Key));

    #endregion

    #region 인쇄

    private void Print()
    {
        GameInstance.Sound.PlayUI(eUISound.Done);
        foreach (var line in mPrintLines)
            line.SetActive(false);
        mBtnSkip.gameObject.SetActive(true);
        mPrinting.Disposable = Observable.Interval(TimeSpan.FromSeconds(PRINT_SECONDS), Scheduler.MainThreadIgnoreTimeScale)
            .Take(mPrintLines.Count)
            .Subscribe(i => mPrintLines[(int)i].SetActive(true), ShowAll);
    }

    private void ShowAll()
    {
        mPrinting.Disposable = null;
        foreach (var line in mPrintLines)
            line.SetActive(true);
        mBtnSkip.gameObject.SetActive(false);
    }

    #endregion

    private void ToggleWage()
    {
        mIsWageOpen = !mIsWageOpen;
        Refresh();
        ShowAll();
    }

    private void OnClickTip()
    {
        var problem = mProblem;
        SelfClose();
        LobbyNavigator.OpenAlert(problem);
    }
}
