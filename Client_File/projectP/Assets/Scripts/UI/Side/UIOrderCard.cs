using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UnityEngine;

// 배달 요청서 한 장(음료, 온도, 추가 재료)과 버튼 하나.
public class UIOrderCard : MonoBehaviour
{
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UIInfoRow mRowTemp;
    [SerializeField] private UIInfoRow mRowExtra;
    [SerializeField] private UIActionButton mButton;

    public void Set(DeliveryOrderData order, string buttonText, Action onClick)
    {
        mIcon.Set(GameInstance.Model.Drink.GetIcon(order.ResultTid));
        mTextName.SetTextEx(order.DrinkName);
        mRowTemp.Set(Localize.Get("Delivery_Temp"), GetTempText(order.Temp));
        mRowExtra.Set(Localize.Get("Delivery_Extra"), GetExtraText(order));
        mButton.Set(buttonText, onClick);
    }

    public static string GetTempText(eDrinkTempType temp) => temp == eDrinkTempType.Ice ? "ICE" : "HOT";

    // "소금 조금, 꿀 많이" / "없음"
    public static string GetExtraText(DrinkCraftData craft)
    {
        List<DeliveryExtraRow> extras = DeliveryModel.GetExtras();
        var texts = Enumerable.Range(0, extras.Count).Where(i => craft.GetExtra(i) > 0)
            .Select(i => Localize.Format(craft.GetExtra(i) == 1 ? "Delivery_ExtraSmall" : "Delivery_ExtraLarge", extras[i].Name)).ToList();
        return texts.Count > 0 ? string.Join(", ", texts) : Localize.Get("Common_None");
    }
}
