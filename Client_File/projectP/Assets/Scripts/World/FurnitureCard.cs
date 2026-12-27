using System.Collections.Generic;
using System.Linq;
using CTable;
using UnityEngine;

// 놓인 가구·시설 카드의 내용. 종류마다 보여 줄 것과 버튼이 다르다. 멈춘 상태면 첫 버튼이 해결하는 곳으로 보낸다.
public static class FurnitureCard
{
    public static bool Build(FurnitureTarget target, WorldCardContent card)
    {
        if (target.Placeable == null || target.PlacementId < 0)
            return false;

        card.Title = GetTitle(target);
        switch (target.Type)
        {
            case eFurnitureType.Counter:
            case eFurnitureType.PickupTable: BuildCounter(target, card); break;
            case eFurnitureType.Kiosk: BuildKiosk(target, card); break;
            case eFurnitureType.DessertTable: BuildStand(target, card); break;
            case eFurnitureType.Oven: BuildOven(target, card); break;
            case eFurnitureType.Stairwell: BuildStairwell(card); break;
            case eFurnitureType.Exit: BuildExit(card); break;
            case eFurnitureType.Mailbox: BuildMailbox(card); break;
            case eFurnitureType.RecipeLab: BuildRecipeLab(card); break;
            case eFurnitureType.ProcessingMachine: BuildKitchen(target, card); break;
            case eFurnitureType.VendingMachine:
            case eFurnitureType.FoodStall: BuildTerraceShop(target, card); break;
            default: BuildOther(target, card); break;
        }

        if (SkinModel.HasSkin(target.Type))
        {
            int placementId = target.PlacementId;
            card.OnCustom = () => LobbyNavigator.OpenSkin(placementId);
        }
        return true;
    }

    // 카드 제목. 커서를 올렸을 때의 이름표도 같다.
    public static string GetTitle(FurnitureTarget target)
    {
        switch (target.Type)
        {
            // 픽업대는 계산대와 같은 카드를 쓴다.
            case eFurnitureType.PickupTable:
                return PlacementModel.GetFacilityTypeName(eFurnitureType.Counter);
            case eFurnitureType.Oven:
                return Localize.Format("Card_OvenTitle", GameInstance.Model.Oven.Ovens.ToList().FindIndex(o => o.PlacementId == target.PlacementId) + 1);
            case eFurnitureType.ProcessingMachine:
                return GameInstance.Model.Kitchen.GetByFurniture(target.Placeable.FurnitureTid)?.Row.Name ?? string.Empty;
            case eFurnitureType.Counter:
            case eFurnitureType.Kiosk:
            case eFurnitureType.DessertTable:
            case eFurnitureType.Stairwell:
            case eFurnitureType.Exit:
            case eFurnitureType.Mailbox:
            case eFurnitureType.RecipeLab:
            case eFurnitureType.VendingMachine:
            case eFurnitureType.FoodStall:
                return PlacementModel.GetFacilityTypeName(target.Type);
            // 테이블·의자·장식은 가구마다 이름이 다르다.
            default:
                return GameInstance.Table.Get<FurnitureRow>(target.Placeable.FurnitureTid)?.Name ?? string.Empty;
        }
    }

    #region 매장

    // 계산대와 픽업대는 같은 카드를 쓴다.
    private static void BuildCounter(FurnitureTarget target, WorldCardContent card)
    {
        var model = GameInstance.Model;
        var soldOut = model.Drink.GetSoldOutDrinks();
        var pickup = Intaraction_PickupTable.GetOnFloor(model.Placement.GetFloorOf(target.PlacementId));
        int making = pickup != null ? pickup.Drinks.Count(d => !d.IsDone) : 0;

        if (soldOut.Count > 0 && !model.Drink.CanMakeAny())
        {
            card.Status = Localize.Get("Card_CounterAllSoldOut");
            card.IsWarning = true;
        }
        else
        {
            card.Status = making > 0 ? Localize.Format("Card_CounterMaking", making) : Localize.Get("Card_CounterIdle");
        }

        var today = model.Business.Today;
        card.AddLine(Localize.Get("Card_TodayDrink"), Localize.Format("Common_Cup", today.DrinkSold));
        card.AddLine(Localize.Get("Card_Sales"), TextFormat.Gold(today.DrinkGold));
        if (soldOut.Count == 0)
        {
            card.AddLine(Localize.Get("Card_SoldOut"), Localize.Get("Common_None"));
        }
        else
        {
            int lackTid = model.Drink.GetLackingIngredients(soldOut[0]).FirstOrDefault();
            string menu = soldOut.Count == 1 ? model.Drink.GetName(soldOut[0]) : Localize.Format("Card_SoldOutMore", model.Drink.GetName(soldOut[0]), soldOut.Count - 1);
            card.AddLine(Localize.Get("Card_SoldOut"), menu);
            card.AddLine(Localize.Get("Card_LackRaw"), model.Storage.GetName(lackTid), () => LobbyNavigator.OpenStorage(lackTid));
        }
        card.AddButton(Localize.Get("Card_BtnIngredient"), () => LobbyNavigator.OpenStorage(eStorageKind.Raw), eCardButtonStyle.Main);
    }

    private static void BuildKiosk(FurnitureTarget target, WorldCardContent card)
    {
        var model = GameInstance.Model;
        int floor = model.Placement.GetFloorOf(target.PlacementId);
        int displayed = model.Stand.GetFloorCount(floor);
        bool hasStand = model.Placement.GetPlacementIds(eFurnitureType.DessertTable, floor).Count > 0;
        card.IsWarning = displayed == 0;
        card.Status = Localize.Get(!hasStand ? "Card_KioskNoStand" : displayed == 0 ? "Card_KioskEmpty" : "Card_KioskSelling");
        card.AddLine(Localize.Get("Card_TodayBread"), Localize.Format("Common_Count", model.Business.Today.DessertSold));
        card.AddLine(Localize.Get("Card_Sales"), TextFormat.Gold(model.Business.Today.BreadGold));
        card.AddLine(Localize.Get("Card_Displayed"), Localize.Format("Common_Count", displayed));
        if (hasStand)
            card.AddButton(Localize.Get("Card_BtnBread"), () => LobbyNavigator.OpenStorage(eStorageKind.Bread), eCardButtonStyle.Main);
        else
            card.AddButton(Localize.Get("Card_BtnStand"), () => LobbyNavigator.OpenFurniture(eFurnitureType.DessertTable), eCardButtonStyle.Main);
    }

    private static void BuildStand(FurnitureTarget target, WorldCardContent card)
    {
        var model = GameInstance.Model;
        var stand = model.Stand.Get(target.PlacementId);
        if (stand == null)
            return;

        card.IsWarning = stand.Count == 0;
        card.Status = stand.Count == 0 ? Localize.Get("Card_StandEmpty") : Localize.Format("Card_StandCount", stand.Count, stand.Slots.Length);
        card.Progress = stand.Count / (float)stand.Slots.Length;
        foreach (int tid in stand.Slots.Where(s => s != 0).Distinct())
            card.AddLine(Localize.Format("Card_StandBread", model.Storage.GetName(tid), stand.CountOf(tid)), TextFormat.Gold(model.Business.GetSalePrice(tid)));

        if (stand.Count == 0)
            card.AddButton(Localize.Get("Card_BtnOven"), LobbyNavigator.GoToOven, eCardButtonStyle.Main);
        else
            card.AddButton(Localize.Get("Card_BtnBread"), () => LobbyNavigator.OpenStorage(eStorageKind.Bread), eCardButtonStyle.Main);
        AddMoveButton(target, card);
    }

    private static void BuildOven(FurnitureTarget target, WorldCardContent card)
    {
        var model = GameInstance.Model;
        var oven = model.Oven.Get(target.PlacementId);
        if (oven == null)
            return;

        string breadName = oven.Bread != null ? model.Storage.GetName(oven.BreadTid.Value) : string.Empty;
        string goodsName = oven.Bread != null ? model.Storage.GetName(oven.Bread.ProcessedTid) : string.Empty;

        void ChangeBread() => LobbyNavigator.OpenBreadSelect(oven.PlacementId);
        switch (oven.State.Value)
        {
            case eOvenState.Empty:
                card.Status = Localize.Get("Card_OvenEmpty");
                card.AddButton(Localize.Get("Card_BtnPickBread"), ChangeBread, eCardButtonStyle.Main);
                return;

            case eOvenState.LackProcessed:
                card.Status = Localize.Format("Card_OvenLack", goodsName);
                card.IsWarning = true;
                card.AddButton(Localize.Get("Card_BtnGoKitchen"), () => LobbyNavigator.GoPlace(eFloorType.Kitchen), eCardButtonStyle.Main);
                card.AddButton(Localize.Get("Card_BtnChangeBread"), ChangeBread);
                break;

            case eOvenState.WaitStorage:
                card.Status = Localize.Format("Card_StorageFull", model.Storage.GetName(oven.DoneTid));
                card.IsWarning = true;
                card.AddButton(Localize.Get("Card_BtnBread"), () => LobbyNavigator.OpenStorage(oven.DoneTid), eCardButtonStyle.Main);
                card.AddButton(Localize.Get("Card_BtnChangeBread"), ChangeBread);
                break;

            default:
                if (oven.IsBaking)
                {
                    card.Status = Localize.Format("Card_OvenBaking", model.Storage.GetName(oven.BakingTid), TextFormat.Seconds(oven.SecondsLeft));
                    card.Progress = oven.Ratio;
                }
                else
                {
                    card.Status = Localize.Get("Card_OvenWaitOpen");
                }
                card.AddButton(Localize.Get("Card_BtnChangeBread"), ChangeBread, eCardButtonStyle.Main);
                AddTrayButton(oven, card);
                break;
        }

        card.AddLine(Localize.Get("Card_OvenBatch"), Localize.Format("Card_OvenTray", oven.BreadPerBake, oven.TrayCount.Value, OvenModel.TrayLimit));
        card.AddLine(goodsName, Localize.Format("Common_Count", model.Storage.GetCount(oven.Bread?.ProcessedTid ?? 0)));
        card.AddLine(Localize.Get("Card_Price"), TextFormat.Gold(model.Business.GetSalePrice(oven.BreadTid.Value)));
    }

    private static void AddTrayButton(OvenData oven, WorldCardContent card)
    {
        if (oven.TrayCount.Value >= OvenModel.TrayLimit)
            return;

        int stage = OvenModel.GetTrayStage(oven.TrayCount.Value + 1);
        long cost = OvenModel.GetTrayCost(oven.TrayCount.Value + 1);
        string reason = GetLockReason(stage, cost);
        card.AddButton(Localize.Get("Card_BtnTray"), () => LobbyNavigator.Confirm(
                Localize.Format("Card_TrayConfirm", TextFormat.Gold(cost)), () => GameInstance.Model.Oven.TryUpgradeTray(oven)),
            eCardButtonStyle.Normal, reason);
    }

    private static void BuildStairwell(WorldCardContent card)
    {
        var floor = GameInstance.Model.Floor;
        card.Status = Localize.Get("Card_StairInfo");
        card.AddLine(Localize.Get("Card_CurrentFloor"), floor.GetName(floor.ViewingFloor.Value));
        card.AddButton(Localize.Get("Side_Floor"), () => LobbyNavigator.OpenPanel(eSideMenu.Floor), eCardButtonStyle.Main);
    }

    private static void BuildExit(WorldCardContent card)
    {
        card.Status = Localize.Get("Card_ExitInfo");
        card.AddLine(Localize.Get("Card_GuestCount"), Localize.Format("Common_Person", GameInstance.Spawn.ActiveCount.Value));
    }

    private static void BuildMailbox(WorldCardContent card)
    {
        var delivery = GameInstance.Model.Delivery;
        int newCount = delivery.NewOrderCount;
        card.Status = newCount > 0 ? Localize.Format("Card_MailNew", newCount) : Localize.Get("Card_MailNone");
        card.AddLine(Localize.Get("Card_MailAccepted"), Localize.Format("Common_Case", delivery.AcceptedOrders.Count()));
        card.AddButton(Localize.Get("Card_BtnOrder"), () => LobbyNavigator.OpenPanel(eSideMenu.Quest), eCardButtonStyle.Main);
    }

    #endregion

    #region 조리실

    private static void BuildRecipeLab(WorldCardContent card)
    {
        int tickets = GameInstance.Model.Item.Ticket;
        card.Status = Localize.Get("Card_LabInfo");
        card.AddLine(Localize.Get("Common_Ticket"), Localize.Format("Common_Sheet", tickets));
        if (tickets > 0)
            card.AddButton(Localize.Get("Card_BtnLab"), LobbyNavigator.OpenLab, eCardButtonStyle.Main);
        else
            card.AddButton(Localize.Get("Card_BtnBuyTicket"), LobbyNavigator.OpenTicketShop, eCardButtonStyle.Main);
    }

    private static void BuildKitchen(FurnitureTarget target, WorldCardContent card)
    {
        var model = GameInstance.Model;
        var facility = model.Kitchen.GetByFurniture(target.Placeable.FurnitureTid);
        if (facility == null)
            return;

        if (!facility.IsUnlocked.Value)
        {
            BuildLockedKitchen(facility, card);
            return;
        }

        string productName = model.Storage.GetName(facility.ProductTid.Value);
        var process = GameInstance.Table.Get<ProcessRow>(facility.ProductTid.Value);
        var worker = model.Staff.GetWorker(facility.Post);

        void ToggleProduct() => target.Expand = target.Expand == FurnitureTarget.eExpand.Product ? FurnitureTarget.eExpand.None : FurnitureTarget.eExpand.Product;
        void ToggleTarget() => target.Expand = target.Expand == FurnitureTarget.eExpand.TargetStock ? FurnitureTarget.eExpand.None : FurnitureTarget.eExpand.TargetStock;

        if (facility.IsWorking)
        {
            card.Status = Localize.Format("Card_KitchenWorking", model.Storage.GetName(facility.BatchTid), TextFormat.Seconds(facility.SecondsLeft));
            card.Progress = facility.Ratio;
        }
        else if (facility.State.Value == eKitchenState.NoStaff)
        {
            card.Status = Localize.Get("Card_NoStaff");
            card.IsWarning = true;
            card.AddButton(Localize.Get("Card_BtnStaff"), () => LobbyNavigator.OpenStaff(facility.Post), eCardButtonStyle.Main);
        }
        else if (facility.State.Value == eKitchenState.LackRaw)
        {
            int lackTid = facility.LackTid;
            card.Status = Localize.Format("Card_KitchenLack", model.Storage.GetName(lackTid));
            card.IsWarning = true;
            var place = GameInstance.Table.Get<IngredientRow>(lackTid)?.Place ?? eIngredientPlace.Farm;
            card.AddButton(Localize.Format("Card_BtnGoPlace", FarmModel.GetPlaceName(place)), () => LobbyNavigator.GoSource(lackTid), eCardButtonStyle.Main);
        }
        else
        {
            card.Status = Localize.Get("Card_KitchenTarget");
        }

        card.AddLine(productName, Localize.Format("Card_KitchenStock", model.Storage.GetCount(facility.ProductTid.Value), facility.TargetStock.Value));
        // 정보는 세 줄까지라 원재료가 둘이면 한 줄에 묶는다.
        if (process != null)
            card.AddLine(string.Join("·", process.RawTids.Select(model.Storage.GetName)),
                string.Join("·", process.RawTids.Select(tid => Localize.Format("Common_Count", model.Storage.GetCount(tid)))),
                () => LobbyNavigator.OpenStorage(KitchenModel.GetScarceRaw(process)));
        card.AddLine(Localize.Get("Card_Worker"), worker != null ? worker.Name : Localize.Get("Common_None"));

        card.AddButton(Localize.Get("Card_BtnProduct"), ToggleProduct, card.Buttons.Count == 0 ? eCardButtonStyle.Main : eCardButtonStyle.Normal);
        card.AddButton(Localize.Get("Card_BtnTarget"), ToggleTarget);

        if (target.Expand == FurnitureTarget.eExpand.Product)
            AddProductOptions(target, facility, card);
        else if (target.Expand == FurnitureTarget.eExpand.TargetStock)
            card.Stepper = new WorldCardStepper
            {
                Text = Localize.Format("Common_Count", facility.TargetStock.Value),
                OnDecrease = () => model.Kitchen.SetTarget(facility, facility.TargetStock.Value - Balance.TargetStep),
                OnIncrease = () => model.Kitchen.SetTarget(facility, facility.TargetStock.Value + Balance.TargetStep),
            };
    }

    private static void AddProductOptions(FurnitureTarget target, KitchenFacilityData facility, WorldCardContent card)
    {
        var storage = GameInstance.Model.Storage;
        foreach (var process in KitchenModel.GetProducts(facility.Tid))
        {
            int tid = process.Tid;
            int rawTid = KitchenModel.GetScarceRaw(process);
            card.Options.Add(new WorldCardOption
            {
                Icon = storage.GetIcon(tid),
                Name = storage.GetName(tid),
                Detail = Localize.Format("Card_ProductDetail", storage.GetCount(tid), storage.GetName(rawTid), storage.GetCount(rawTid)),
                IsSelected = facility.ProductTid.Value == tid,
                OnClick = () =>
                {
                    GameInstance.Model.Kitchen.SetProduct(facility, tid);
                    target.Expand = FurnitureTarget.eExpand.None;
                },
            });
        }
    }

    private static void BuildLockedKitchen(KitchenFacilityData facility, WorldCardContent card)
    {
        var kitchen = GameInstance.Model.Kitchen;
        var products = KitchenModel.GetProducts(facility.Tid);
        long cost = kitchen.GetNextUnlockCost();
        string first = products.Count > 0 ? GameInstance.Model.Storage.GetName(products[0].Tid) : string.Empty;

        card.Status = Localize.Get("Card_Locked");
        card.AddLine(Localize.Get("Card_Makes"), products.Count > 1 ? Localize.Format("Card_MakesMore", first, products.Count - 1) : first);
        card.AddLine(Localize.Get("Card_UnlockCost"), TextFormat.Gold(cost));
        string reason = GetLockReason(kitchen.GetNextUnlockStage(), cost);
        if (reason != null)
            card.AddLine(Localize.Get("Card_Need"), reason);
        card.AddButton(Localize.Get("Common_Unlock"), () => kitchen.TryUnlock(facility), eCardButtonStyle.Main, reason);
    }

    #endregion

    #region 테라스·그 밖

    private static void BuildTerraceShop(FurnitureTarget target, WorldCardContent card)
    {
        var shop = GameInstance.Model.Terrace.Get(target.PlacementId);
        if (shop == null)
            return;

        int placementId = target.PlacementId;
        card.IsWarning = shop.Stock.Value <= 0;
        card.Status = Localize.Get(shop.Stock.Value > 0 ? "Card_ShopSelling" : "Card_ShopEmpty");
        card.Progress = shop.Stock.Value / (float)Balance.VendingStock;
        card.AddLine(Localize.Get("Card_ShopStock"), Localize.Format("Common_CountOf", shop.Stock.Value, Balance.VendingStock));
        card.AddLine(Localize.Get("Common_Today"), Localize.Format("Card_ShopToday", shop.TodaySold, TextFormat.Gold(shop.TodayGold)));
        if (target.Type == eFurnitureType.FoodStall)
            card.AddLine(Localize.Get("Card_StallWaiting"), Localize.Format("Common_Person", GameInstance.WayPoint.GetUserCount(target.TargetTransform)));
        card.AddButton(Localize.Get("Card_BtnRefill"), () =>
        {
            if (!GameInstance.Model.Terrace.Refill(placementId))
                return;
            GameInstance.Sound.PlayUI(eUISound.Get);
            GameInstance.Model.Alert.ShowToast(Localize.Get("Card_RefillDone"));
        }, eCardButtonStyle.Main, shop.Stock.Value < Balance.VendingStock ? null : Localize.Get("Card_RefillFull"));
        AddMoveButton(target, card);
    }

    // 테이블·의자·장식: 이름과 [옮기기].
    private static void BuildOther(FurnitureTarget target, WorldCardContent card)
    {
        int floor = GameInstance.Model.Placement.GetFloorOf(target.PlacementId);
        bool isSeat = target.Type == eFurnitureType.Stool || target.Type == eFurnitureType.DiningTable;
        if (isSeat && GameInstance.Model.Floor.GetFloorType(floor) == eFloorType.Terrace)
        {
            var (total, used) = GameInstance.WayPoint.GetSeatCount(floor);
            card.Status = used < total ? Localize.Format("Card_SeatFree", total - used) : Localize.Get("Card_SeatFull");
            card.AddLine(Localize.Get("Card_Seat"), Localize.Format("Common_Count", total));
            card.AddLine(Localize.Get("Card_SeatReserved"), Localize.Format("Common_Person", used));
        }
        else
        {
            card.Status = Localize.Get("Card_FurnitureInfo");
        }
        AddMoveButton(target, card);
    }

    private static void AddMoveButton(FurnitureTarget target, WorldCardContent card)
    {
        string reason = GameInstance.Model.Placement.GetMoveLockReason(target.Placeable);
        var placeable = target.Placeable;
        card.AddButton(Localize.Get("Card_BtnMove"), () => LobbyNavigator.StartMove(placeable), eCardButtonStyle.Normal, reason);
    }

    // 단계나 골드가 모자라면 그 이유, 아니면 null.
    public static string GetLockReason(int stage, long cost)
    {
        if (stage == 0)
            return Localize.Get("Floor_LockLater");
        if (stage > GameInstance.Model.Cafe.Stage.Value)
            return Localize.Format("Floor_LockStage", stage);
        long gold = GameInstance.Model.Item.Gold;
        return gold < cost ? Localize.Format("Common_LackGold", TextFormat.Gold(cost - gold)) : null;
    }

    #endregion
}
