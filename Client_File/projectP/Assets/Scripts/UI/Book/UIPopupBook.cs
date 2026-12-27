using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 책장에서 고른 책을 펼친 창(프리팹 UI_Popup_Book). 왼쪽 쪽에서 고르고 오른쪽 쪽에서 읽는다. 책 다섯 권이 같은 틀을 쓴다.
// 펼친 채로 오른쪽 패널에서 다른 책을 고르면 그 책으로 바뀐다.
public class UIPopupBook : UIWndBase, IUIParam<UIPopupBook.Param>
{
    public struct Param
    {
        public eBookType Book;
        // 처음부터 펼칠 기록. 0이면 첫 기록.
        public int RecordTid;
    }

    private const float REFRESH_SECONDS = 0.5f;

    [Header("Cover")]
    [SerializeField] private Image mCover;
    [Tooltip("책장의 책등과 같은 표지색. eBookType 순서.")]
    [SerializeField] private Color[] mCoverColors;

    [Header("Left")]
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [Tooltip("재료 책에만 보이는 일반재료 / 가공재료 탭.")]
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;
    [SerializeField] private GameObject mEmptyBook;

    [Header("Right")]
    [SerializeField] private GameObject mRecordRoot;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [SerializeField] private UIInfoRow mLineTemplate;

    private UITemplateList<UIItemCell> mCells;
    private UITemplateList<UIInfoRow> mLines;
    private List<int> mIds = new List<int>();
    private int mSelectedId;
    private Param mParam;

    public eBookType CurrentBook { get; private set; }

    public override eUIType GetUIType() => eUIType.PopupBook;

    public override void Init()
    {
        base.Init();
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mLines = new UITemplateList<UIInfoRow>(mLineTemplate);
        mTabs.Init(_ => ShowRecords(0));
        this.RepeatWhileActive(REFRESH_SECONDS, RefreshRecord);
    }

    public void Set(Param param) => mParam = param;

    public override void Open()
    {
        base.Open();
        CurrentBook = mParam.Book;
        mCover.color = mCoverColors[(int)CurrentBook];
        bool isProcessed = CurrentBook == eBookType.Ingredient && GameInstance.Table.Get<IngredientRow>(mParam.RecordTid)?.Kind == eIngredientKind.Processed;
        mTabs.gameObject.SetActive(CurrentBook == eBookType.Ingredient);
        mTabs.Mark(isProcessed ? 1 : 0);
        ShowRecords(mParam.RecordTid);
    }

    protected override void OnLanguageChanged() => ShowRecords(mSelectedId);

    private void ShowRecords(int selectId)
    {
        mIds = BookCatalog.GetIds(CurrentBook, mTabs.Selected);
        mTextTitle.SetTextEx(Localize.Get("Book_Title" + CurrentBook));
        mTextCount.SetTextEx(Localize.Format("Common_CountOf", mIds.Count(id => BookCatalog.IsFound(CurrentBook, id)), mIds.Count));
        mTextCount.gameObject.SetActive(mIds.Count > 0);
        mEmptyBook.SetActive(mIds.Count == 0);
        mRecordRoot.SetActive(mIds.Count > 0);

        // 0은 늘 첫 기록이다(시설 책의 빵 진열대도 번호가 0이라 목록에서 찾지 않는다).
        Select(selectId != 0 && mIds.Contains(selectId) ? selectId : mIds.FirstOrDefault());
        Canvas.ForceUpdateCanvases();
        mScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(mIds.IndexOf(mSelectedId) / Mathf.Max(1f, mIds.Count - 1f));
    }

    private void Select(int id)
    {
        mSelectedId = id;
        GameInstance.Model.RecipeBook.MarkSeen(id);
        mCells.Show(mIds, (cell, recordId) =>
        {
            cell.Set(BookCatalog.GetIcon(CurrentBook, recordId), null, () => Select(recordId), recordId == mSelectedId, !BookCatalog.IsFound(CurrentBook, recordId));
            cell.SetNew(GameInstance.Model.RecipeBook.IsNew(recordId));
        });
        RefreshRecord();
    }

    private void RefreshRecord()
    {
        if (!mIds.Contains(mSelectedId))
            return;

        bool isFound = BookCatalog.IsFound(CurrentBook, mSelectedId);
        mIcon.Set(BookCatalog.GetIcon(CurrentBook, mSelectedId), !isFound);
        mTextName.SetTextEx(isFound ? BookCatalog.GetName(CurrentBook, mSelectedId) : "???");
        mTextDesc.SetTextEx(isFound ? BookCatalog.GetDesc(CurrentBook, mSelectedId) : BookCatalog.GetUnknownDesc(CurrentBook, mSelectedId));
        mLines.Show(isFound ? BookCatalog.GetLines(CurrentBook, mSelectedId) : new List<(string label, string value)>(), (row, line) => row.Set(line.label, line.value));
    }
}
