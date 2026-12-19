using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 도감(프리팹 UI_Popup_Collection). 로비 오른쪽 패널 [도감] 화면(UISideCollectionView)에서 레시피를 누르면
// 그 분류 탭·레시피를 펼친 채로 열린다(Param) — 상세 보기 창. ForestCafe UI Lab 레시피 북 시안 기준 책 형태.
// 왼쪽 페이지: 분류 탭(전체/음료/디저트) + 레시피 목록(번호·썸네일·분류·이름·발견 상태).
// 오른쪽 페이지: 선택한 레시피 상세(번호·이름·분류 도장·그림·오늘의 기록·재료 목록).
// 발견 여부는 RecipeBookModel(음료 = 레시피 연구소 개발, 디저트 = 기본 발견 + 상점가 레시피 구매)을 그대로 쓴다.
public class UIPopupCollection : UIWndBase, IUIParam<UIPopupCollection.Param>
{
    public struct Param
    {
        // 처음 보여 줄 분류 탭.
        public CollectionEntries.eFilter Filter;
        // 처음 펼칠 레시피 Tid. 0이면 첫 번째 발견 레시피.
        public int SelectTid;
    }

    private static readonly string[] TAB_KEYS = CollectionEntries.FILTER_KEYS;
    private static readonly string[] CHAPTER_KEYS = { "Collection_ChapterAll", "Collection_ChapterDrink", "Collection_ChapterDessert" };

    [Header("Tabs")]
    [SerializeField] private UIButtonEx[] mTabButtons;
    [SerializeField] private TextMeshProUGUI[] mTabTexts;
    [SerializeField] private GameObject[] mTabSelectedMarks;
    [SerializeField] private TextMeshProUGUI mTextChapter;
    [SerializeField] private TextMeshProUGUI mTextChapterCount;

    [Header("List")]
    [SerializeField] private UIScrollEx mScrollEx;
    [SerializeField] private GameObject mRowPrefab;

    [Header("Detail")]
    [SerializeField] private TextMeshProUGUI mTextBookmark;
    [SerializeField] private TextMeshProUGUI mTextRecipeNumber;
    [SerializeField] private TextMeshProUGUI mTextRecipeName;
    [SerializeField] private TextMeshProUGUI mTextCategoryStamp;
    [SerializeField] private Image mImageArt;
    [SerializeField] private TextMeshProUGUI mTextArtPlaceholder;
    [SerializeField] private TextMeshProUGUI mTextNote;
    [SerializeField] private GameObject[] mIngredientRoots;
    [SerializeField] private TextMeshProUGUI[] mIngredientNames;
    [SerializeField] private TextMeshProUGUI[] mIngredientOwned;

    private readonly List<UIScrollCollectionData> mAllEntries = new List<UIScrollCollectionData>();
    private CollectionEntries.eFilter mTab = CollectionEntries.eFilter.All;
    private int mSelectedTid;
    private Param mRequest;

    public override eUIType GetUIType() => eUIType.PopupCollection;

    public override void Init()
    {
        base.Init();

        mScrollEx.Init(mRowPrefab);
        mScrollEx.SetOnSelect(OnSelectRow);

        for (int i = 0; i < mTabButtons.Length; i++)
        {
            var tab = (CollectionEntries.eFilter)i;
            mTabButtons[i].OnSubscribeOnClick(() => SelectTab(tab)).AddTo(this);
        }
    }

    public override void Open()
    {
        base.Open();

        // UIManager가 Set(param) 뒤에 Open()을 부른다.
        mAllEntries.Clear();
        mAllEntries.AddRange(CollectionEntries.Build());
        mSelectedTid = mRequest.SelectTid;
        SelectTab(mRequest.Filter);
    }

    public void Set(Param param)
    {
        mRequest = param;
    }

    public static string GetCategoryName(bool isDrink) => Localize.Get(isDrink ? "Common_Drink" : "Common_Dessert");

    private void OnSelectRow(UIScrollRow row)
    {
        if (row is not UIScrollCollection collectionRow || collectionRow.CurrentData == null)
            return;

        SelectEntry(collectionRow.CurrentData);
    }

    private IEnumerable<UIScrollCollectionData> GetEntries(CollectionEntries.eFilter tab)
    {
        return CollectionEntries.Filter(mAllEntries, tab);
    }

    private void SelectTab(CollectionEntries.eFilter tab)
    {
        mTab = tab;

        for (int i = 0; i < mTabButtons.Length; i++)
        {
            var entries = GetEntries((CollectionEntries.eFilter)i).ToList();
            if (i < mTabTexts.Length)
                mTabTexts[i].SetTextEx($"{Localize.Get(TAB_KEYS[i])} {entries.Count(e => e.Discovered)}/{entries.Count}");
            if (i < mTabSelectedMarks.Length)
                mTabSelectedMarks[i].SetActive(i == (int)tab);
        }

        var list = GetEntries(tab).ToList();
        mTextChapter.SetTextEx(Localize.Get(CHAPTER_KEYS[(int)tab]));
        mTextChapterCount.SetTextEx(Localize.Format("Collection_FoundCount", list.Count(e => e.Discovered), list.Count));

        mScrollEx.SetData(list);
        mScrollEx.ScrollToTop();

        // 선택 중인 레시피가 이 탭에 없으면 첫 번째 발견 레시피(없으면 첫 항목)를 펼친다.
        var selected = list.FirstOrDefault(e => e.Tid == mSelectedTid)
            ?? list.FirstOrDefault(e => e.Discovered)
            ?? list.FirstOrDefault();
        SelectEntry(selected);
    }

    private void SelectEntry(UIScrollCollectionData entry)
    {
        mSelectedTid = entry?.Tid ?? 0;

        for (int i = 0; i < mScrollEx.ActiveCount; i++)
        {
            if (mScrollEx.GetRow(i) is UIScrollCollection row)
                row.SetSelected(row.CurrentData != null && row.CurrentData.Tid == mSelectedTid);
        }

        RefreshDetail(entry);
    }

    private void RefreshDetail(UIScrollCollectionData entry)
    {
        if (entry == null)
        {
            mTextBookmark.SetTextEx(string.Empty);
            mTextRecipeNumber.SetTextEx(string.Empty);
            mTextRecipeName.SetTextEx(Localize.Get("Collection_NoRecipe"));
            mTextCategoryStamp.SetTextEx(string.Empty);
            mImageArt.enabled = false;
            mTextArtPlaceholder.SetTextEx(string.Empty);
            mTextNote.SetTextEx(string.Empty);
            SetIngredients(null, false);
            return;
        }

        var menuRow = GameInstance.Table.Get<CTable.MenuItemRow>(entry.Tid);

        mTextBookmark.SetTextEx(Localize.Get(entry.Discovered ? "Collection_Found" : "Collection_NotFound"));
        mTextRecipeNumber.SetTextEx($"RECIPE {entry.Number:00}");
        mTextRecipeName.SetTextEx(entry.Discovered ? menuRow?.Name ?? entry.Tid.ToString() : "???");
        mTextCategoryStamp.SetTextEx(GetStampText(entry));

        // 메뉴 아이콘, 아이콘 없는 음료는 테이블 재료 순서로 그린 컵 그림(DrinkPortrait).
        if (entry.Discovered)
            DrinkPortrait.Apply(mImageArt, entry.Tid);
        else
            mImageArt.enabled = false;
        mTextArtPlaceholder.SetTextEx(mImageArt.enabled ? string.Empty : "?");

        mTextNote.SetTextEx(entry.Discovered ? GetNote(entry) : GetUndiscoveredHint(entry));
        SetIngredients(GetIngredients(entry), entry.Discovered);
    }

    private static string GetStampText(UIScrollCollectionData entry)
    {
        if (!entry.IsDrink)
            return GetCategoryName(false);

        var drinkRow = GameInstance.Table.Get<CTable.DrinkRow>(entry.Tid);
        if (drinkRow == null)
            return GetCategoryName(true);

        return $"{GetCategoryName(true)} | {(drinkRow.DrinkTempType == CTable.eDrinkTempType.Ice ? "ICE" : "HOT")}";
    }

    // 디저트는 Dessert.csv Desc, 음료는 Drink.csv Desc를 쓴다. 음료 Desc가 비어 있으면 온도·종류로 문장을 만든다.
    private static string GetNote(UIScrollCollectionData entry)
    {
        if (!entry.IsDrink)
        {
            var dessertRow = GameInstance.Table.Get<CTable.DessertRow>(entry.Tid);
            var tags = dessertRow.GetTags().ToList();
            string desc = dessertRow?.Desc ?? string.Empty;
            return tags.Count > 0 ? $"{desc}\n{Localize.Format("Collection_Taste", LocalizeTag.JoinTags(tags))}" : desc;
        }

        var drinkRow = GameInstance.Table.Get<CTable.DrinkRow>(entry.Tid);
        if (drinkRow == null)
            return string.Empty;

        var ingredientTable = GameInstance.Table.GetTable<CTable.DrinkIngredientRow>();
        var drinkTags = GetDrinkIngredientTids(drinkRow)
            .SelectMany(tid => ingredientTable?.Get(tid).GetTags() ?? Enumerable.Empty<string>())
            .Distinct()
            .ToList();

        string note = string.IsNullOrEmpty(drinkRow.Desc)
            ? Localize.Format(drinkRow.DrinkTempType == CTable.eDrinkTempType.Ice ? "Collection_DrinkNoteIce" : "Collection_DrinkNoteHot", GetDrinkTypeName(drinkRow.DrinkType))
            : drinkRow.Desc;
        return drinkTags.Count > 0 ? $"{note}\n{Localize.Format("Collection_Taste", LocalizeTag.JoinTags(drinkTags))}" : note;
    }

    private static string GetUndiscoveredHint(UIScrollCollectionData entry)
    {
        return entry.IsDrink
            ? Localize.Get("Collection_HintDrink")
            : Localize.Get("Collection_HintDessert");
    }

    private static string GetDrinkTypeName(CTable.eDrinkType type)
    {
        switch (type)
        {
            case CTable.eDrinkType.Coffee: return Localize.Get("DrinkType_Coffee");
            case CTable.eDrinkType.Tea: return Localize.Get("DrinkType_Tea");
            case CTable.eDrinkType.Ade: return Localize.Get("DrinkType_Ade");
            case CTable.eDrinkType.Juice: return Localize.Get("DrinkType_Juice");
            case CTable.eDrinkType.Smoothie: return Localize.Get("DrinkType_Smoothie");
            case CTable.eDrinkType.BubbleTea: return Localize.Get("DrinkType_BubbleTea");
            default: return string.Empty;
        }
    }

    private static IEnumerable<int> GetDrinkIngredientTids(CTable.DrinkRow row)
    {
        return new[] { row.DrinkIngredient1, row.DrinkIngredient2, row.DrinkIngredient3, row.DrinkIngredient4, row.DrinkIngredient5 }
            .Where(tid => tid != 0);
    }

    // (재료 이름, 보유 수량) 목록.
    private static List<(string Name, int Owned)> GetIngredients(UIScrollCollectionData entry)
    {
        var result = new List<(string, int)>();

        if (entry.IsDrink)
        {
            var drinkRow = GameInstance.Table.Get<CTable.DrinkRow>(entry.Tid);
            if (drinkRow == null) return result;

            foreach (int tid in GetDrinkIngredientTids(drinkRow))
                result.Add((GameInstance.Table.Get<CTable.DrinkIngredientRow>(tid)?.Name ?? tid.ToString(), GetOwned(tid)));
        }
        else
        {
            foreach (int tid in GameInstance.Table.Get<CTable.DessertRow>(entry.Tid).GetIngredientTids())
                result.Add((GameInstance.Table.Get<CTable.DessertIngredientRow>(tid)?.Name ?? tid.ToString(), GetOwned(tid)));
        }

        return result;
    }

    private static int GetOwned(int ingredientTid) => GameInstance.Model.Ingredient.Get(ingredientTid)?.Count.Value ?? 0;

    // 미발견 레시피는 재료 개수만 보여 주고 이름은 가린다.
    private void SetIngredients(List<(string Name, int Owned)> ingredients, bool discovered)
    {
        for (int i = 0; i < mIngredientRoots.Length; i++)
        {
            bool active = ingredients != null && i < ingredients.Count;
            mIngredientRoots[i].SetActive(active);
            if (!active) continue;

            mIngredientNames[i].SetTextEx(discovered ? ingredients[i].Name : "???");
            mIngredientOwned[i].SetTextEx(discovered ? Localize.Format("Common_OwnedCount", ingredients[i].Owned) : string.Empty);
        }
    }
}
