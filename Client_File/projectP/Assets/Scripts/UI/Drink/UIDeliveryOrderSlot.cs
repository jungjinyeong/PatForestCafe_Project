using System;
using System.Text;
using UnityEngine;
using TMPro;
using UniRx;
using Extension;

// 주문 레일의 둘기딜리버리 주문서 1장. 빈 자리면 mEmptyRoot만 보인다.
public class UIDeliveryOrderSlot : UIBase
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mOrderRoot;
    [SerializeField] private GameObject mEmptyRoot;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private TextMeshProUGUI mTextOrderNo;
    [SerializeField] private TextMeshProUGUI mTextDrink;
    [SerializeField] private TextMeshProUGUI mTextRequests;

    public DeliveryOrderData Order { get; private set; }

    public void Init(Action onClick)
    {
        mButton.OnSubscribeOnClick(onClick).AddTo(this);
    }

    public void Set(DeliveryOrderData order)
    {
        Order = order;

        mButton.interactable = order != null;
        if (mOrderRoot != null) mOrderRoot.SetActive(order != null);
        if (mEmptyRoot != null) mEmptyRoot.SetActive(order == null);
        SetSelected(false);

        if (order == null)
            return;

        mTextOrderNo.SetTextEx(Localize.Format("Delivery_OrderNo", order.OrderNo));
        mTextDrink.SetTextEx(GameInstance.Model.Drink.GetName(order.DrinkTid));
        mTextRequests.SetTextEx(BuildRequestText(order));
    }

    public void SetSelected(bool selected)
    {
        if (mSelectedMark != null)
            mSelectedMark.SetActive(selected && Order != null);
    }

    private static string BuildRequestText(DeliveryOrderData order)
    {
        var sb = new StringBuilder();
        if (order.HasTopping)
        {
            string toppingName = GameInstance.Table.Get<CTable.DrinkIngredientRow>(order.ToppingIngredientTid)?.Name;
            sb.AppendLine(Localize.Format("Delivery_Topping", toppingName));
        }
        if (order.HasIncludeTag)
            sb.AppendLine(Localize.Format("Delivery_Include", LocalizeTag.GetTagName(order.IncludeTag)));
        if (order.HasExcludeTag)
            sb.AppendLine($"<color=#B14935>{Localize.Format("Delivery_Exclude", LocalizeTag.GetTagName(order.ExcludeTag))}</color>");
        return sb.ToString().TrimEnd();
    }
}
