using UnityEngine;

// 오븐 — 매장층(B3~1F)마다 기본으로 놓이는 철거·판매 불가 시설(Furniture.csv 30065, eFurnitureType.Oven).
// 로비에서 누르면(배치 모드가 아닐 때) 오븐 제작 화면(UIPopupDessertProduction)을 연다. 클릭 판정은 InputManager가 한다.
public class Intaraction_Oven : MonoBehaviour
{
    public void OpenProduction()
    {
        if (GameInstance.UI == null)
            return;

        GameInstance.UI.Open<UIPopupDessertProduction, UIPopupDessertProduction.Param>(eUIType.PopupDessertProduction,
            new UIPopupDessertProduction.Param());
    }
}
