using System.Linq;
using UnityEngine;

// 메뉴판 — 누르면 지금 파는 음료 수, 오늘 가장 많이 팔린 음료, 품절 메뉴를 카드로 보여 준다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_MenuBoard : MonoBehaviour, IFurnitureCard
{
    public void BuildCard(WorldCardContent card)
    {
        var model = GameInstance.Model;
        var soldOut = model.Drink.GetSoldOutDrinks();
        int selling = model.RecipeBook.GetDiscoveredTids().Count(tid => model.Drink.Get(tid) != null) - soldOut.Count;

        card.IsWarning = selling <= 0;
        card.Status = selling > 0 ? Localize.Format("Card_MenuSelling", selling) : Localize.Get("Card_CounterAllSoldOut");

        int topDrink = model.Business.GetTopDrink();
        card.AddLine(Localize.Get("Card_MenuTop"), topDrink != 0 ? model.Drink.GetName(topDrink) : Localize.Get("Common_None"));
        FurnitureCard.AddSoldOutLines(card, soldOut);
        card.AddButton(Localize.Get("Card_BtnDrinkBook"), () => LobbyNavigator.OpenBook(eBookType.Drink), eCardButtonStyle.Main);
    }
}
