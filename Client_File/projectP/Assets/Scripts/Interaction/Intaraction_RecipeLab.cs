using UnityEngine;

// 레시피 연구대 — 특별층(생산 공방) 필수 시설(eFurnitureType.RecipeLab). 층에 마지막 하나는 철거·보관 불가.
// 레시피 연구실 입구: 로비에서 누르면(배치 모드가 아닐 때) UIPopupRecipeLab을 연다. 클릭 판정은 InputManager가 한다.
// (가공섬의 레시피 연구소 건물은 그림만 남고 누르는 기능은 꺼져 있다.)
public class Intaraction_RecipeLab : MonoBehaviour
{
    public void OpenRecipeLab()
    {
        if (GameInstance.UI == null)
            return;

        GameInstance.UI.Open<UIPopupRecipeLab, UIPopupRecipeLab.Param>(eUIType.PopupRecipeLab, new UIPopupRecipeLab.Param());
    }
}
