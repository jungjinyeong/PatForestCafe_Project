using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// 로비 키보드 단축키: 1~9, 0 = 오른쪽 메뉴, W·S = 위아래 층, Q·E·R·T = 조리실·밭·목장·마을(다시 누르면 카페), Esc = 한 단계 닫기.
// 전체 화면 창(연구, 커피머신, 정산)이 떠 있으면 Esc만 듣고, 정산은 Esc로도 닫지 않는다.
public class LobbyShortcuts : MonoBehaviour
{
    // eSideMenu 순서.
    private static readonly Key[] MENU_KEYS =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
    };

    private UIRootLobby mRoot;

    private void Awake() => mRoot = GetComponent<UIRootLobby>();

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || IsTyping() || GameInstance.UI.IsPopupOpen(eUIType.PopupSettlement))
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            GoBack();
            return;
        }
        if (GameInstance.UI.IsPopupOpen(eUIType.PopupRecipeLab) || GameInstance.UI.IsPopupOpen(eUIType.PopupCoffeeMachine) || GameInstance.UI.IsPopupOpen(eUIType.PopupConfirm))
            return;

        for (int i = 0; i < MENU_KEYS.Length; i++)
        {
            if (keyboard[MENU_KEYS[i]].wasPressedThisFrame)
            {
                mRoot.SidePanel.Toggle((eSideMenu)i);
                return;
            }
        }

        // 배치 모드에서는 R이 가구를 돌리는 키다.
        if (GameInstance.Model.Placement.IsEditMode.Value)
            return;
        if (keyboard.wKey.wasPressedThisFrame)
            GoNextFloor(1);
        else if (keyboard.sKey.wasPressedThisFrame)
            GoNextFloor(-1);
        else if (keyboard.qKey.wasPressedThisFrame)
            LobbyNavigator.TogglePlace(CTable.eFloorType.Kitchen);
        else if (keyboard.eKey.wasPressedThisFrame)
            LobbyNavigator.TogglePlace(CTable.eFloorType.Farm);
        else if (keyboard.rKey.wasPressedThisFrame)
            LobbyNavigator.TogglePlace(CTable.eFloorType.Ranch);
        else if (keyboard.tKey.wasPressedThisFrame)
            LobbyNavigator.TogglePlace(CTable.eFloorType.Village);
    }

    // 확인 창 → 커피머신 위의 추가 재료 창 → 들고 있는 가구 → 열린 카드 → 팝업 → 메뉴 → 카페 순서로 하나씩 닫는다.
    private void GoBack()
    {
        var placement = GameInstance.Model.Placement;
        if (GameInstance.UI.IsPopupOpen(eUIType.PopupConfirm))
            GameInstance.UI.Close(eUIType.PopupConfirm);
        else if (GameInstance.UI.IsPopupOpen(eUIType.PopupDrinkExtra))
            GameInstance.UI.Close(eUIType.PopupDrinkExtra);
        else if (placement.IsPlacing.Value)
            placement.Cancel();
        else if (mRoot.Overlay.IsAnyOpen)
            mRoot.Overlay.CloseAll();
        else if (GameInstance.UI.HasOpenPopup())
            GameInstance.UI.CloseAllPopups();
        else if (mRoot.SidePanel.Current != eSideMenu.Alert)
            mRoot.SidePanel.Show(eSideMenu.Alert);
        else
        {
            if (!GameInstance.Model.Floor.IsCafeFloor(GameInstance.Model.Floor.ViewingFloor.Value))
                LobbyNavigator.GoFloor(GameInstance.Model.Floor.LastCafeFloor);
            return;
        }
        GameInstance.Sound.PlayUI(eUISound.Close);
    }

    // 열린 카페 층 사이만 오간다. 밭·목장·조리실·마을에서는 마지막으로 본 카페 층으로 돌아간다.
    private static void GoNextFloor(int step)
    {
        var floor = GameInstance.Model.Floor;
        int viewing = floor.ViewingFloor.Value;
        if (!floor.IsCafeFloor(viewing))
        {
            LobbyNavigator.GoFloor(floor.LastCafeFloor);
            return;
        }

        int next = floor.GetNextCafeFloor(viewing, step);
        if (next != viewing)
            LobbyNavigator.GoFloor(next);
    }

    private static bool IsTyping()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField input) && input.isFocused;
    }
}
