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
    // 좁은 카드라 추가 재료 이름은 하나만 적고 나머지는 수로 적는다. 전부는 커피머신의 주문서에 나온다.
    private const int CARD_EXTRA_MAX = 1;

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
        mRowExtra.Set(Localize.Get("Delivery_Extra"), GetExtraText(order, CARD_EXTRA_MAX));
        mButton.Set(buttonText, onClick);
    }

    public static string GetTempText(eDrinkTempType temp) => temp == eDrinkTempType.Ice ? "ICE" : "HOT";

    // "소금 조금" / "소금 조금 외 2" / "없음"
    private static string GetExtraText(DrinkCraftData craft, int maxNames)
    {
        var texts = GetExtraTexts(craft);
        if (texts.Count == 0)
            return Localize.Get("Common_None");
        string names = string.Join(", ", texts.Take(maxNames));
        return texts.Count > maxNames ? Localize.Format("Storage_UseMore", names, texts.Count - maxNames) : names;
    }

    // 추가 재료마다 "소금 조금".
    public static List<string> GetExtraTexts(DrinkCraftData craft)
    {
        List<DeliveryExtraRow> extras = DeliveryModel.GetExtras();
        return craft.GetExtraIndexes().Where(i => i < extras.Count)
            .Select(i => Localize.Format(craft.GetExtra(i) == 1 ? "Delivery_ExtraSmall" : "Delivery_ExtraLarge", extras[i].Name)).ToList();
    }
}
