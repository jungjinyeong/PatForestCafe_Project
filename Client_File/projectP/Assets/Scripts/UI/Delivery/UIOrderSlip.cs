using System;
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
    [Tooltip("블렌더와 탬핑을 짐작하는 한 줄.")]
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
        mRowExtra.Set(Localize.Get("Delivery_Extra"), UIOrderCard.GetExtraText(order), craft != null && craft.IsSameExtras(order) ? UIColors.GOOD : UIColors.TEXT);
        mTextHint.SetTextEx(GetHintText(order));
        mTextHint.gameObject.SetActive(!isSending);
        mSendMark.SetActive(isSending);
    }

    public bool Contains(Vector2 screenPosition) => gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPosition, null);

    // "부드럽고 진하게"
    private static string GetHintText(DrinkCraftData craft) =>
        $"“{Localize.Get("Delivery_HintBlend" + craft.Blend)} {Localize.Get("Delivery_HintTamp" + craft.Tamp)}”";
}
