using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 창고 패널: 원재료 / 가공품 / 빵 탭, 4열 칸(가진 것만), 고른 물건 설명. 첫 버튼은 지금 상태에 맞는 해결 화면으로 보낸다.
public class UISideStorageView : UISideView
{
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;
    [SerializeField] private TextMeshProUGUI mTextMax;
    [Tooltip("이 탭에 가진 것이 없을 때의 안내.")]
    [SerializeField] private GameObject mEmpty;

    [Header("Info")]
    [SerializeField] private GameObject mInfoRoot;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [SerializeField] private UIInfoRow mRowSource;
    [SerializeField] private UIInfoRow mRowUse;
    [SerializeField] private UIActionButton mBtnAction;

    private UITemplateList<UIItemCell> mCells;
    private eStorageKind mKind = eStorageKind.Raw;
    private int mSelectedTid;

    public override void Init()
    {
        base.Init();
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mTabs.Init(index => SelectKind((eStorageKind)index));
        mTextMax.SetTextEx(Localize.Format("Storage_Max", Balance.StorageMax));
    }

    // 아이콘 줄에서 열면 언제나 원재료 탭의 첫 칸부터 본다.
    public override void Open()
    {
        SetKind(eStorageKind.Raw);
        base.Open();
    }

    public void SelectKind(eStorageKind kind)
    {
        SetKind(kind);
        Refresh();
    }

    // 알림이나 카드에서 왔을 때 그 물건이 있는 탭을 열고 고른다.
    public void Select(int tid)
    {
        var item = GameInstance.Model.Storage.Get(tid);
        if (item == null)
            return;
        SetKind(item.Kind);
        mSelectedTid = tid;
        Refresh();
    }

    protected override void Refresh()
    {
        var items = GetItems(mKind);
        mEmpty.SetActive(items.Count == 0);
        mCells.Show(items, (cell, item) =>
        {
            int count = item.Count.Value;
            cell.Set(item.Icon, null, () => { mSelectedTid = item.Tid; Refresh(); }, item.Tid == mSelectedTid, count == 0);
            cell.SetCount(count.ToString(), count == 0 || item.IsFull ? UIColors.ORANGE_LIGHT : UIColors.WHITE);
        });
        RefreshInfo(GameInstance.Model.Storage.Get(mSelectedTid));
    }

    // 가지고 있는 것만 보여 준다. 고른 물건은 0개여도 남긴다(모자란 재료 알림에서 왔거나, 보는 동안 다 썼을 때).
    private List<StorageItemData> GetItems(eStorageKind kind) =>
        GameInstance.Model.Storage.GetByKind(kind).Where(i => i.Count.Value > 0 || i.Tid == mSelectedTid).ToList();

    private void SetKind(eStorageKind kind)
    {
        mKind = kind;
        mTabs.Mark((int)kind);
        mSelectedTid = 0;
        mSelectedTid = GetItems(kind).FirstOrDefault()?.Tid ?? 0;
        mScroll.verticalNormalizedPosition = 1f;
    }

    private void RefreshInfo(StorageItemData item)
    {
        mInfoRoot.SetActive(item != null);
        if (item == null)
            return;

        int count = item.Count.Value;
        mIcon.Set(item.Icon, count == 0);
        mTextName.SetTextEx(item.Name);
        mTextCount.SetTextEx(item.IsFull ? Localize.Format("Storage_CountFull", count, Balance.StorageMax) : Localize.Format("Common_CountOf", count, Balance.StorageMax));
        mTextCount.color = item.IsFull ? UIColors.WARN : UIColors.MUTED;

        if (item.Kind == eStorageKind.Bread)
            RefreshBread(item);
        else
            RefreshIngredient(item);
    }

    private void RefreshBread(StorageItemData item)
    {
        var model = GameInstance.Model;
        if (model.Bread.IsMix(item.Tid))
        {
            RefreshMixedBread(item);
            return;
        }
        mRowSource.Set(Localize.Get("Card_Price"), TextFormat.Gold(model.Business.GetSalePrice(item.Tid)));

        var floors = model.Stand.Stands.Where(s => s.CountOf(item.Tid) > 0).Select(s => model.Floor.GetName(model.Placement.GetFloorOf(s.PlacementId))).Distinct().ToList();
        mRowUse.Set(Localize.Get("Storage_SoldAt"), floors.Count > 0 ? Localize.Format("Storage_StandFloors", string.Join(", ", floors)) : Localize.Get("Common_None"));

        if (model.RecipeBook.IsDiscovered(item.Tid))
            mBtnAction.Set(Localize.Get("Storage_BtnOven"), LobbyNavigator.GoToOven);
        else
            mBtnAction.Set(Localize.Get("Storage_BtnRecipe"), () => LobbyNavigator.OpenShopItem(eZzikTab.Recipe, item.Tid));
    }

    // 추가 재료를 넣은 빵: 무엇을 넣었는지와 특성을 보여 주고, 가격은 개수 옆에 적는다.
    private void RefreshMixedBread(StorageItemData item)
    {
        var bread = GameInstance.Model.Bread;
        var extras = bread.GetExtras(item.Tid);
        mTextCount.SetTextEx(Localize.Format("Storage_CountPrice", item.Count.Value, TextFormat.Gold(GameInstance.Model.Business.GetSalePrice(item.Tid))));
        mRowSource.Set(Localize.Get("Oven_Extra"), BreadModel.GetExtraText(extras, 2));
        mRowUse.Set(Localize.Get("Oven_Trait"), BreadModel.GetTagText(bread.GetRow(item.Tid), extras));
        mBtnAction.Set(Localize.Get("Storage_BtnOven"), LobbyNavigator.GoToOven);
    }

    private void RefreshIngredient(StorageItemData item)
    {
        var soldOut = GetSoldOutText(item);
        mRowSource.Set(Localize.Get("Storage_Source"), IngredientUse.GetSourceText(item.Tid));
        mRowUse.Set(Localize.Get(soldOut != null ? "Card_SoldOut" : "Card_UsedFor"), soldOut ?? IngredientUse.GetSummary(item.Tid), soldOut != null ? UIColors.WARN : UIColors.TEXT);

        var place = item.Ingredient.Place;
        if (item.IsFull && TryGetUser(item, out string userName, out var goUser))
            mBtnAction.Set(Localize.Format("Storage_BtnUser", userName), goUser);
        else if (place == eIngredientPlace.Shop)
            mBtnAction.Set(Localize.Get("Storage_BtnBuy"), () => LobbyNavigator.OpenShopItem(eZzikTab.Ingredient, item.Tid));
        else if (place == eIngredientPlace.Kitchen)
            mBtnAction.Set(Localize.Format("Storage_BtnUser", FarmModel.GetPlaceName(place)), () => LobbyNavigator.GoSource(item.Tid));
        else if (IsGrowing(item))
            mBtnAction.Set(Localize.Format("Storage_BtnUser", FarmModel.GetPlaceName(place)), () => LobbyNavigator.GoSource(item.Tid));
        else
            mBtnAction.Set(Localize.Format(place == eIngredientPlace.Ranch ? "Storage_BtnRaise" : "Storage_BtnPlant", FarmModel.GetPlaceName(place)), () => LobbyNavigator.OpenPlant(item.Tid));
    }

    private static bool IsGrowing(StorageItemData item) => GameInstance.Model.Farm.GetSlots(item.Ingredient.Place).Any(s => s.ItemTid.Value == item.Tid);

    // 0개일 때는 이 재료가 없어 품절된 메뉴를 먼저 보여 준다.
    private static string GetSoldOutText(StorageItemData item)
    {
        if (item.Count.Value > 0)
            return null;
        List<int> drinks = IngredientUse.GetDrinks(item.Tid);
        if (drinks.Count == 0)
            return null;
        string first = GameInstance.Model.Drink.GetBaseName(drinks[0]);
        return drinks.Count == 1 ? first : Localize.Format("Storage_UseMore", first, drinks.Count - 1);
    }

    // 가득 찬 재료를 쓰는 곳: 원재료는 가공 시설, 가공품은 오븐. 음료에만 쓰는 재료는 없다.
    private static bool TryGetUser(StorageItemData item, out string name, out System.Action go)
    {
        name = null;
        go = null;
        if (item.Kind == eStorageKind.Processed)
        {
            name = PlacementModel.GetFacilityTypeName(eFurnitureType.Oven);
            go = LobbyNavigator.GoToOven;
            return GameInstance.Model.Oven.Ovens.Count > 0;
        }

        var product = IngredientUse.GetProducts(item.Tid).FirstOrDefault();
        var facility = product != null ? GameInstance.Model.Kitchen.Get(product.FacilityTid) : null;
        if (facility == null)
            return false;
        name = facility.Row.Name;
        go = () => LobbyNavigator.GoPlace(eFloorType.Kitchen);
        return true;
    }
}
