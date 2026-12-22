using System.Collections.Generic;
using System.Linq;
using TMPro;
using UniRx;
using UnityEngine;
using Extension;

// 창고(프리팹 UI_Popup_Warehouse, 로비 하단 [창고]). ForestCafe UI Lab 창고 시안 기준.
// 왼쪽: 분류 탭(가공섬 재료 / 디저트) + 보관 품목 그리드. 오른쪽: 선택한 품목 상세.
// - 가공섬 재료 = IngredientModel(음료 재료 + 빵 재료) 중 보유 수량이 있는 것.
// - 디저트 = 오븐에서 구워 창고에 보관 중인(진열 전) 빵 재고(DessertData.ProducedCount).
// 보관 용량/확장은 기획 미정이라 아직 없다(총 보관 수량만 표시).
public class UIPopupWarehouse : UIWndBase, IUIParam<UIPopupWarehouse.Param>
{
    public struct Param
    {
    }

    private enum eTab
    {
        Ingredients,
        Desserts,
    }

    private static readonly string[] TAB_KEYS = { "Warehouse_TabIngredient", "Common_Dessert" };

    [Header("Tabs")]
    [SerializeField] private UIButtonEx[] mTabButtons;
    [SerializeField] private TextMeshProUGUI[] mTabTexts;
    [SerializeField] private GameObject[] mTabSelectedMarks;
    [SerializeField] private TextMeshProUGUI mTextTotal;

    [Header("Grid")]
    [SerializeField] private Transform mGridContent;
    [SerializeField] private UIWarehouseCell mCellTemplate;
    [SerializeField] private TextMeshProUGUI mTextEmpty;

    [Header("Detail")]
    [SerializeField] private GameObject mDetailRoot;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextCategoryStamp;
    [SerializeField] private TextMeshProUGUI mTextGlyph;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [SerializeField] private GameObject[] mInfoRoots;
    [SerializeField] private TextMeshProUGUI[] mInfoLabels;
    [SerializeField] private TextMeshProUGUI[] mInfoValues;

    private readonly List<UIWarehouseCell> mCells = new List<UIWarehouseCell>();
    private readonly CompositeDisposable mCountDisposables = new CompositeDisposable();
    private eTab mTab = eTab.Ingredients;
    private int mSelectedTid;

    public override eUIType GetUIType() => eUIType.PopupWarehouse;

    public override void Init()
    {
        base.Init();

        if (mCellTemplate != null)
            mCellTemplate.gameObject.SetActive(false);

        for (int i = 0; i < mTabButtons.Length; i++)
        {
            var tab = (eTab)i;
            mTabButtons[i].OnSubscribeOnClick(() => SelectTab(tab)).AddTo(this);
        }
    }

    public override void Open()
    {
        base.Open();

        mSelectedTid = 0;
        SubscribeCounts();
        SelectTab(eTab.Ingredients);
    }

    public void Set(Param param)
    {
    }

    private void OnDisable()
    {
        mCountDisposables.Clear();
    }

    private void OnDestroy()
    {
        mCountDisposables.Dispose();
    }

    private void OnSelectCell(UIWarehouseCell cell)
    {
        SelectEntry(cell.Data);
    }

    // 열려 있는 동안 공방 생산/오븐 보관 등으로 수량이 바뀌면 현재 탭을 다시 그린다.
    private void SubscribeCounts()
    {
        mCountDisposables.Clear();

        WarehouseEntries.ObserveChanges()
            .Subscribe(_ => Refresh())
            .AddTo(mCountDisposables);
    }

    private static List<UIWarehouseCellData> GetEntries(eTab tab)
    {
        return WarehouseEntries.Get(tab == eTab.Desserts ? WarehouseEntries.eFilter.Desserts : WarehouseEntries.eFilter.Ingredients);
    }

    private void SelectTab(eTab tab)
    {
        mTab = tab;
        mSelectedTid = 0;
        Refresh();
    }

    private void Refresh()
    {
        int total = 0;
        for (int i = 0; i < mTabButtons.Length; i++)
        {
            var entries = GetEntries((eTab)i);
            int sum = entries.Sum(e => e.Count);
            total += sum;
            if (i < mTabTexts.Length)
                mTabTexts[i].SetTextEx($"{Localize.Get(TAB_KEYS[i])} {entries.Count}");
            if (i < mTabSelectedMarks.Length)
                mTabSelectedMarks[i].SetActive(i == (int)mTab);
        }
        mTextTotal.SetTextEx(Localize.Format("Warehouse_Total", total));

        var list = GetEntries(mTab);
        RebuildGrid(list);
        mTextEmpty.gameObject.SetActive(list.Count == 0);
        mTextEmpty.SetTextEx(mTab == eTab.Desserts
            ? Localize.Get("Warehouse_EmptyDessertDetail")
            : Localize.Get("Warehouse_EmptyIngredientDetail"));

        // 선택 중인 품목이 사라졌으면 첫 항목을 펼친다.
        SelectEntry(list.FirstOrDefault(e => e.Tid == mSelectedTid) ?? list.FirstOrDefault());
    }

    private void RebuildGrid(List<UIWarehouseCellData> list)
    {
        while (mCells.Count < list.Count)
        {
            var cell = Instantiate(mCellTemplate, mGridContent);
            cell.Bind(OnSelectCell);
            mCells.Add(cell);
        }

        for (int i = 0; i < mCells.Count; i++)
        {
            bool active = i < list.Count;
            mCells[i].gameObject.SetActive(active);
            if (active)
                mCells[i].SetData(list[i]);
        }
    }

    private void SelectEntry(UIWarehouseCellData entry)
    {
        mSelectedTid = entry?.Tid ?? 0;

        foreach (var cell in mCells)
            cell.SetSelected(cell.gameObject.activeSelf && cell.Data != null && cell.Data.Tid == mSelectedTid);

        RefreshDetail(entry);
    }

    private void RefreshDetail(UIWarehouseCellData entry)
    {
        if (mDetailRoot != null)
            mDetailRoot.SetActive(entry != null);
        if (entry == null)
            return;

        mTextName.SetTextEx(entry.Name);
        mTextGlyph.SetTextEx(string.IsNullOrEmpty(entry.Name) ? "?" : entry.Name.Substring(0, 1));

        var infos = new List<(string label, string value)>();
        string category, desc;
        IEnumerable<string> tags;

        if (entry.IsDessert)
        {
            var dessert = GameInstance.Model.Dessert.Get(entry.Tid);
            var row = GameInstance.Table.Get<CTable.DessertRow>(entry.Tid);
            category = Localize.Get("Common_Dessert");
            desc = row?.Desc ?? string.Empty;
            tags = row.GetTags();
            infos.Add((Localize.Get("Warehouse_InfoCategory"), Localize.Get("Warehouse_OvenDessert")));
            infos.Add((Localize.Get("Warehouse_InfoCount"), Localize.Format("Common_CountPiece", entry.Count)));
            if (dessert != null)
            {
                var qualities = DessertQuality.HIGH_TO_LOW
                    .Where(q => dessert.GetProduced(q) > 0)
                    .Select(q => $"<color={DessertQuality.GetColorHex(q)}>{DessertQuality.GetName(q)}</color> {dessert.GetProduced(q)}");
                infos.Add((Localize.Get("Warehouse_InfoQuality"), string.Join(" · ", qualities)));
            }
        }
        else
        {
            var ingredient = GameInstance.Table.Get<CTable.IngredientRow>(entry.Tid);
            if (ingredient.IsDessert())
            {
                var quality = DessertQuality.FromGrade(ingredient.Grade);
                // 공용 재료(Both)는 "음료 재료 · 빵 재료"로 표시한다.
                category = ingredient.IsDrink()
                    ? $"{Localize.Get("Warehouse_DrinkIngredient")} · {Localize.Get("Warehouse_DessertIngredient")}"
                    : Localize.Get("Warehouse_DessertIngredient");
                desc = ingredient.Desc;
                tags = ingredient.GetTags();
                infos.Add((Localize.Get("Warehouse_InfoCategory"), $"{category} · {LocalizeTag.GetCategoryName(ingredient.Category)}"));
                infos.Add((Localize.Get("Warehouse_InfoCount"), Localize.Format("Common_CountPiece", entry.Count)));
                infos.Add((Localize.Get("Warehouse_InfoGrade"), $"<color={DessertQuality.GetColorHex(quality)}>{DessertQuality.GetName(quality)}</color>"));
            }
            else
            {
                category = Localize.Get("Warehouse_DrinkIngredient");
                desc = ingredient?.Desc ?? string.Empty;
                tags = ingredient.GetTags();
                infos.Add((Localize.Get("Warehouse_InfoCategory"), category));
                infos.Add((Localize.Get("Warehouse_InfoCount"), Localize.Format("Common_CountPiece", entry.Count)));
            }
        }

        var tagList = tags?.ToList() ?? new List<string>();
        if (tagList.Count > 0)
            infos.Add((Localize.Get("Warehouse_InfoTags"), LocalizeTag.JoinTags(tagList)));

        mTextCategoryStamp.SetTextEx(category);
        mTextDesc.SetTextEx(string.IsNullOrEmpty(desc) ? Localize.Get(entry.IsDessert ? "Warehouse_DefaultDessertDesc" : "Warehouse_DefaultIngredientDesc") : desc);

        for (int i = 0; i < mInfoRoots.Length; i++)
        {
            bool active = i < infos.Count;
            mInfoRoots[i].SetActive(active);
            if (!active) continue;
            mInfoLabels[i].SetTextEx(infos[i].label);
            mInfoValues[i].SetTextEx(infos[i].value);
        }
    }
}
