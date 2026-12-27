using System.Linq;
using Extension;
using TMPro;
using UnityEngine;

// 의뢰 패널. 지금은 배달 요청만 있다: 수락한 배달(만들러 가기)과 우편함의 새 요청(수락하기).
public class UISideQuestView : UISideView
{
    [SerializeField] private TextMeshProUGUI mTextAccepted;
    [SerializeField] private UIOrderCard mAcceptedTemplate;
    [SerializeField] private GameObject mEmptyAccepted;
    [SerializeField] private TextMeshProUGUI mTextNew;
    [SerializeField] private UIOrderCard mNewTemplate;
    [SerializeField] private GameObject mEmptyNew;
    [Tooltip("리뷰 별로 모으는 스탬프.")]
    [SerializeField] private UIInfoRow mRowStamp;

    private UITemplateList<UIOrderCard> mAcceptedCards;
    private UITemplateList<UIOrderCard> mNewCards;

    public override void Init()
    {
        base.Init();
        mAcceptedCards = new UITemplateList<UIOrderCard>(mAcceptedTemplate);
        mNewCards = new UITemplateList<UIOrderCard>(mNewTemplate);
    }

    protected override void Refresh()
    {
        var delivery = GameInstance.Model.Delivery;
        var accepted = delivery.AcceptedOrders.ToList();
        var news = delivery.NewOrders.ToList();

        mTextAccepted.SetTextEx(Localize.Format("Quest_Accepted", accepted.Count));
        mAcceptedCards.Show(accepted, (card, order) => card.Set(order, Localize.Get("Quest_BtnMake"), () => LobbyNavigator.OpenCoffeeMachine(order)));
        mEmptyAccepted.SetActive(accepted.Count == 0);

        mTextNew.SetTextEx(Localize.Format("Quest_New", news.Count));
        mNewCards.Show(news, (card, order) => card.Set(order, Localize.Get("Quest_BtnAccept"), () => Accept(order)));
        mEmptyNew.SetActive(news.Count == 0);

        mRowStamp.Set(Localize.Get("Quest_Stamp"), Localize.Format("Quest_StampValue", delivery.Stamps.Value, Balance.StampPerReward));
    }

    private void Accept(DeliveryOrderData order)
    {
        GameInstance.Model.Delivery.Accept(order);
        GameInstance.Sound.PlayUI(eUISound.Get);
        Refresh();
    }
}
