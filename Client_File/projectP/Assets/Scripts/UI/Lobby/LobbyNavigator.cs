using System;
using System.Linq;
using CTable;

// 카드·알림·패널의 버튼이 "거기로 보내는" 이동을 한곳에 모은 것. 로비 화면이 열려 있지 않으면 아무 일도 하지 않는다.
public static class LobbyNavigator
{
    private static UIRootLobby Root
    {
        get
        {
            var root = GameInstance.UI != null ? GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby) : null;
            // 파괴된 오브젝트는 ?.로 걸러지지 않으므로 진짜 null로 바꿔 준다.
            return root != null ? root : null;
        }
    }

    #region 패널

    public static void OpenPanel(eSideMenu menu)
    {
        GameInstance.Sound.PlayUI(eUISound.Open);
        Root?.SidePanel.Show(menu);
    }

    // 창고 패널에서 그 물건을 고른 채로 연다.
    public static void OpenStorage(int itemTid)
    {
        OpenPanel(eSideMenu.Storage);
        Root?.SidePanel.Storage.Select(itemTid);
    }

    public static void OpenStorage(eStorageKind kind)
    {
        OpenPanel(eSideMenu.Storage);
        Root?.SidePanel.Storage.SelectKind(kind);
    }

    // 직원 패널에서 보낼 곳을 미리 고른 채로 연다.
    public static void OpenStaff(eStaffPost destination)
    {
        OpenPanel(eSideMenu.Staff);
        Root?.SidePanel.Staff.SelectDestination(destination);
    }

    // 직원 패널에서 그 직원을 고른 채로 연다.
    public static void OpenStaff(StaffData staff)
    {
        OpenPanel(eSideMenu.Staff);
        Root?.SidePanel.Staff.SelectStaff(staff);
    }

    // 알림 한 줄을 해결하는 화면으로 바로 보낸다.
    public static void OpenAlert(AlertData alert)
    {
        GameInstance.Model.Alert.MarkRead(alert);
        switch (alert.Type)
        {
            case eAlertType.StorageFull:
            case eAlertType.IngredientShort:
            case eAlertType.ProcessShort: OpenStorage(alert.Key); break;
            case eAlertType.NoStaff: OpenStaff((eStaffPost)alert.Key); break;
            case eAlertType.NewOrder:
            case eAlertType.Review: OpenPanel(eSideMenu.Quest); break;
            case eAlertType.OvenDone: GoPlacement(alert.Key); break;
        }
    }

    #endregion

    #region 팝업·전체 화면

    public static void OpenTablet(eTabletApp app) => OpenTablet(new UIPopupTablet.Param { App = app });

    // 찍찍이의 연구권 탭.
    public static void OpenTicketShop() => OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Zzik, Tab = (int)eZzikTab.Ticket });

    // 찍찍이에서 그 상품(씨앗·레시피)을 고른 채로 연다.
    public static void OpenShopItem(eZzikTab tab, int itemTid) => OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Zzik, Tab = (int)tab, ItemTid = itemTid });

    // 문자에서 그 재료를 심도록 부탁하는 화면을 연다. 씨앗이 없으면 찍찍이의 씨앗 상품을 연다.
    public static void OpenPlant(int ingredientTid)
    {
        var row = GameInstance.Table.Get<IngredientRow>(ingredientTid);
        if (row == null)
            return;
        if (!GameInstance.Model.Farm.IsSeedUnlocked(ingredientTid))
        {
            OpenShopItem(eZzikTab.Farm, ingredientTid);
            return;
        }
        // 빈 칸이 있으면 빈 칸부터, 없으면 첫 칸을 바꾸도록 고른다.
        var slots = GameInstance.Model.Farm.GetSlots(row.Place).Where(s => s.IsUnlocked.Value).ToList();
        OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Chat, Slot = slots.FirstOrDefault(s => s.ItemTid.Value == 0) ?? slots.FirstOrDefault(), ItemTid = ingredientTid });
    }

    // 똘이의 층 해금 탭에서 그 층을 고른 채로 연다.
    public static void OpenFloorShop(int floor) => OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Ttol, Tab = (int)eTtolTab.Floor, ItemTid = floor });

    // 그 종류의 가구를 놓으러 간다. 보관 중인 것이 있으면 가구 패널을, 없으면 똘이의 가구 탭을 연다.
    public static void OpenFurniture(eFurnitureType type)
    {
        var tids = GameInstance.Table.GetTable<FurnitureRow>().All.Values.Where(r => r.FurnitureType == type).Select(r => r.Tid).OrderBy(tid => tid).ToList();
        if (tids.Any(tid => GameInstance.Model.Placement.GetStoredCount(tid, false) > 0))
            OpenPanel(eSideMenu.Furniture);
        else
            OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Ttol, Tab = (int)eTtolTab.Furniture, ItemTid = tids.FirstOrDefault() });
    }

    // 문자에서 그 칸을 고른 채로 연다.
    public static void OpenChat(FarmSlotData slot) => OpenTablet(new UIPopupTablet.Param { App = eTabletApp.Chat, Slot = slot });

    private static void OpenTablet(UIPopupTablet.Param param) => OpenPopup<UIPopupTablet, UIPopupTablet.Param>(eUIType.PopupTablet, param);

    public static void OpenSkin(int placementId) => OpenPopup<UIPopupSkin, UIPopupSkin.Param>(eUIType.PopupSkin, new UIPopupSkin.Param { PlacementId = placementId });

    public static void OpenBreadSelect(int placementId) =>
        OpenPopup<UIPopupBreadSelect, UIPopupBreadSelect.Param>(eUIType.PopupBreadSelect, new UIPopupBreadSelect.Param { PlacementId = placementId });

    public static void OpenBook(eBookType book, int recordTid = 0) =>
        OpenPopup<UIPopupBook, UIPopupBook.Param>(eUIType.PopupBook, new UIPopupBook.Param { Book = book, RecordTid = recordTid });

    public static void OpenLab() => OpenPopup<UIPopupRecipeLab, UIPopupRecipeLab.Param>(eUIType.PopupRecipeLab, new UIPopupRecipeLab.Param());

    public static void OpenCoffeeMachine(DeliveryOrderData order = null) =>
        OpenPopup<UIPopupCoffeeMachine, UIPopupCoffeeMachine.Param>(eUIType.PopupCoffeeMachine, new UIPopupCoffeeMachine.Param { Order = order });

    public static void OpenSettlement() => OpenPopup<UIPopupSettlement, UIPopupSettlement.Param>(eUIType.PopupSettlement, new UIPopupSettlement.Param());

    // 골드가 많이 들거나 되돌릴 수 없는 일 앞의 확인 창.
    public static void Confirm(string message, Action onOk) => Confirm(new UIPopupConfirm.Param { Message = message, OnOk = onOk });

    public static void Confirm(UIPopupConfirm.Param param)
    {
        GameInstance.Sound.PlayUI(eUISound.Open);
        GameInstance.UI.Open<UIPopupConfirm, UIPopupConfirm.Param>(eUIType.PopupConfirm, param);
    }

    // 팝업은 한 번에 하나만 뜬다. 카드와 배치 모드는 함께 닫는다.
    private static void OpenPopup<T, TParam>(eUIType type, TParam param) where T : UIWndBase where TParam : struct
    {
        GameInstance.Sound.PlayUI(eUISound.Open);
        Root?.Overlay.CloseAll();
        GameInstance.Model.Placement.SetEditMode(false);
        GameInstance.UI.CloseAllPopups(type);
        GameInstance.UI.Open<T, TParam>(type, param);
    }

    #endregion

    #region 장소 이동

    public static void GoFloor(int floor)
    {
        var model = GameInstance.Model.Floor;
        if (Root == null || !model.IsUnlocked(floor))
            return;

        GameInstance.Sound.PlayUI(eUISound.Tap);
        GameInstance.Model.Placement.SetEditMode(false);
        GameInstance.UI.CloseAllPopups();
        Root.Overlay.CloseAll();
        Root.SidePanel.Show(eSideMenu.Alert);
        if (model.ViewingFloor.Value != floor)
            Root.FloorCamera.MoveToFloor(floor);
    }

    public static void GoPlace(eFloorType type) => GoFloor(GameInstance.Model.Floor.GetPlaceFloor(type));

    // 조리실·밭·목장 버튼과 단축키. 이미 그곳을 보고 있으면 카페로 돌아간다. 창에 가려져 있으면 창만 닫는다.
    public static void TogglePlace(eFloorType type)
    {
        var model = GameInstance.Model.Floor;
        if (model.GetFloorType(model.ViewingFloor.Value) == type && !GameInstance.UI.HasOpenPopup())
            GoFloor(model.LastCafeFloor);
        else
            GoPlace(type);
    }

    // 재료를 만드는 곳으로 간다. 밭·목장에서 나지 않으면 찍찍이의 재료 탭을 연다.
    public static void GoSource(int ingredientTid)
    {
        switch (GameInstance.Table.Get<IngredientRow>(ingredientTid)?.Place)
        {
            case eIngredientPlace.Farm: GoPlace(eFloorType.Farm); break;
            case eIngredientPlace.Ranch: GoPlace(eFloorType.Ranch); break;
            case eIngredientPlace.Kitchen: GoPlace(eFloorType.Kitchen); break;
            case eIngredientPlace.Shop: OpenShopItem(eZzikTab.Ingredient, ingredientTid); break;
        }
    }

    // 오븐이 있는 층으로 가서 카드를 연다. 지금 층에 있으면 그 오븐을 먼저 고른다.
    public static void GoToOven()
    {
        var placement = GameInstance.Model.Placement;
        int viewing = GameInstance.Model.Floor.ViewingFloor.Value;
        var oven = GameInstance.Model.Oven.Ovens.OrderBy(o => placement.GetFloorOf(o.PlacementId) == viewing ? 0 : 1).FirstOrDefault();
        if (oven != null)
            GoPlacement(oven.PlacementId);
    }

    // 놓인 가구가 있는 층으로 가서 그 카드를 연다.
    public static void GoPlacement(int placementId)
    {
        if (Root == null)
            return;
        GoFloor(GameInstance.Model.Placement.GetFloorOf(placementId));
        Root.Overlay.ShowPlacementCard(placementId);
    }

    #endregion

    // 배치 모드로 바꾸고 그 가구를 바로 든다.
    public static void StartMove(PlaceableObject placeable)
    {
        if (placeable == null)
            return;
        GameInstance.Sound.PlayUI(eUISound.Tap);
        Root?.Overlay.CloseAll();
        GameInstance.Model.Placement.SetEditMode(true);
        placeable.BeginPickUp();
    }
}
