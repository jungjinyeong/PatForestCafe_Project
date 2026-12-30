using System;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 커피머신 위에 걸린 배달 주문서 한 장. 지금 고른 온도·추가 재료가 주문과 맞으면 그 줄이 초록색이 된다.
public class UIOrderSlip : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UIInfoRow mRowTemp;
    [SerializeField] private UIInfoRow mRowExtra;
    [Tooltip("세기 항목마다 단계를 짐작하는 말.")]
    [SerializeField] private TextMeshProUGUI mTextHint;
    [Tooltip("보낼 컵을 고르는 동안 힌트 대신 보이는 \"여기로 보내기\".")]
    [SerializeField] private GameObject mSendMark;

    private Action mOnClick;

    public DeliveryOrderData Order { get; private set; }

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    // craft: 지금 고르고 있는 조건. 고른 주문서가 아니면 null.
    public void Set(DeliveryOrderData order, DrinkCraftData craft, bool isSelected, bool isSending, Action onClick)
    {
        Order = order;
        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);
        mIcon.Set(GameInstance.Model.Drink.GetIcon(order.ResultTid));
        mTextName.SetTextEx(order.DrinkName);
        mRowTemp.Set(Localize.Get("Delivery_Temp"), UIOrderCard.GetTempText(order.Temp), craft != null && craft.Temp == order.Temp ? UIColors.GOOD : UIColors.TEXT);
        var extras = UIOrderCard.GetExtraTexts(order);
        mRowExtra.Set(Localize.Get("Delivery_Extra"), extras.Count > 0 ? string.Join("\n", extras) : Localize.Get("Common_None"), craft != null && craft.IsSameExtras(order) ? UIColors.GOOD : UIColors.TEXT);
        mTextHint.SetTextEx(GetHintText(order));
        mTextHint.gameObject.SetActive(!isSending);
        mSendMark.SetActive(isSending);
    }

    public bool Contains(Vector2 screenPosition) => gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPosition, null);

    // “진하게, 거품 가득, 아주 달게”
    private static string GetHintText(DrinkCraftData craft) =>
        $"“{string.Join(", ", DeliveryModel.GetStrengths(craft.DrinkTid).Select(s => DrinkStrengthText.GetHint(s, craft.GetStrength(s.Tid))))}”";
}
