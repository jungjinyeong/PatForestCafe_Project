using TMPro;
using UniRx;
using UnityEngine;
using Extension;

// 영업 정산 팝업(프리팹 UI_Popup_Settlement). 영업 종료(BusinessModel.State == Closed) 시 GameModeLobby가 연다.
// [확인]은 영업 종료 상태에서만 동작하며 다음 날 영업 준비로 넘어간다
// (영업 시작은 탑바의 [영업 시작] 버튼). 버튼 필드 이름(mBtnNextDay)은 프리팹 연결을 유지하려고 그대로 둔다.
public class UIPopupSettlement : UIWndBase, IUIParam<UIPopupSettlement.Param>
{
    public struct Param
    {
    }

    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI[] mRowLabels;
    [SerializeField] private TextMeshProUGUI[] mRowValues;
    [SerializeField] private UIButtonEx mBtnNextDay;
    [SerializeField] private TextMeshProUGUI mTextNextDay;

    public override eUIType GetUIType() => eUIType.PopupSettlement;

    public override void Init()
    {
        base.Init();

        mBtnNextDay.OnSubscribeOnClick(OnClickConfirm).AddTo(this);
    }

    public override void Open()
    {
        base.Open();

        Refresh();
    }

    public void Set(Param param)
    {
    }

    private void OnClickConfirm()
    {
        SelfClose();
        GameModeLobby.ConfirmSettlement();
    }

    private void Refresh()
    {
        var business = GameInstance.Model.Business;
        bool isClosed = business.State.Value == eBusinessState.Closed;

        mTextTitle.SetTextEx(Localize.Format("Lobby_SettlementTitle", business.GetDateText(business.Day.Value)));

        var rows = new (string label, string value)[]
        {
            (Localize.Get("Lobby_SettlementSales"), $"{business.TodayGold.Value:N0} G"),
            (Localize.Get("Lobby_SettlementDessertSold"), Localize.Format("Common_CountPiece", business.TodayDessertSold.Value)),
            (Localize.Get("Lobby_SettlementDrinkSold"), Localize.Format("Common_CountCup", business.TodayDrinkSold.Value)),
            (Localize.Get("Lobby_SettlementDelivered"), Localize.Format("Common_CountCase", business.TodayDelivered.Value)),
            (Localize.Get("Lobby_SettlementVisitors"), Localize.Format("Common_CountPeople", business.TodayVisitors.Value)),
            (Localize.Get("Lobby_SettlementExp"), $"+{business.TodayExp.Value}"),
        };

        for (int i = 0; i < mRowLabels.Length && i < mRowValues.Length; i++)
        {
            bool active = i < rows.Length;
            mRowLabels[i].transform.parent.gameObject.SetActive(active);
            if (!active) continue;
            mRowLabels[i].SetTextEx(rows[i].label);
            mRowValues[i].SetTextEx(rows[i].value);
        }

        mBtnNextDay.interactable = isClosed;
        mTextNextDay.SetTextEx(Localize.Get(isClosed ? "Common_Confirm" : "Lobby_StateOpen"));
    }
}
