using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 레시피 연구(프리팹 UI_Popup_RecipeLab, 전체 화면). 재료를 누르면 컵과 연구 노트에 바로 담기고,
// [만들기]를 누르면 연구권 1장과 재료를 써서 새 음료를 찾는다. 빗나가면 재료의 절반과 힌트 하나를 받는다.
// 보는 동안 영업 시계는 멈추고 밭·목장·조리실은 계속 돌아간다.
public class UIPopupRecipeLab : UIWndBase, IUIParam<UIPopupRecipeLab.Param>
{
    public struct Param { }

    private const float REFRESH_SECONDS = 0.25f;

    private static readonly eDrinkTempType[] TEMPS = { eDrinkTempType.Hot, eDrinkTempType.Ice };

    [Header("Top")]
    [SerializeField] private TextMeshProUGUI mTextTicket;

    [Header("Stage")]
    [SerializeField] private UIRecipeLabStage mStage;
    [Tooltip("연출을 건너뛰는 전면 버튼.")]
    [SerializeField] private UIButtonEx mBtnSkip;

    [Header("Ingredient")]
    [Tooltip("HOT / ICE.")]
    [SerializeField] private UITabBar mTemps;
    [SerializeField] private UIItemCell mCellTemplate;
    [SerializeField] private UIActionButton mBtnClear;
    [SerializeField] private UIActionButton mBtnMake;
    [SerializeField] private GameObject mCostRoot;
    [SerializeField] private TextMeshProUGUI mTextCost;

    [Header("Result")]
    [SerializeField] private GameObject mResultRoot;
    [SerializeField] private UIPixelIcon mResultIcon;
    [SerializeField] private TextMeshProUGUI mTextResultTitle;
    [SerializeField] private TextMeshProUGUI mTextResultBody;
    [SerializeField] private UIActionButton mBtnBook;
    [SerializeField] private UIActionButton mBtnContinue;

    private readonly RecipeLabModel mModel = new RecipeLabModel();
    private readonly SerialDisposable mSequence = new SerialDisposable();
    private UITemplateList<UIItemCell> mCells;
    private List<IngredientRow> mIngredients;
    // 만들기를 누른 뒤 아직 보여 주지 않은 결과. 재료와 연구권은 이미 썼다.
    private RecipeLabResult mPending;

    public override eUIType GetUIType() => eUIType.PopupRecipeLab;

    public override void Init()
    {
        base.Init();
        mStage.Init();
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        mTemps.Init(index => SetTemp(TEMPS[index]));
        mBtnSkip.OnSubscribeOnClick(ShowResult).AddTo(this);
        mSequence.AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
    }

    public void Set(Param param) { }

    public override void Open()
    {
        base.Open();
        GameInstance.Time.SetBusinessPaused(this, true);
        GameInstance.UI.HudController.SetTopbarVisible(false);

        // 물은 창고에 보이지 않지만 재료로는 쓴다. 얼음은 ICE를 고르면 저절로 들어간다.
        mIngredients = GameInstance.Table.GetTable<IngredientRow>().All.Values
            .Where(r => r.IsDrink && r.Tid != DrinkModel.ICE_INGREDIENT_TID).OrderBy(r => r.Tid).ToList();
        mResultRoot.SetActive(false);
        mModel.SetTemp(TEMPS[mTemps.Selected]);
        ClearCup();
    }

    // 담은 재료는 닫으면 비운다. 연출 도중에 닫으면 결과를 한 줄로 알려 준다.
    private void OnDisable()
    {
        // 게임을 끄는 중에는 매니저가 먼저 없어질 수 있다.
        if (GameInstance.Time == null || GameInstance.UI == null)
            return;

        GameInstance.Time.SetBusinessPaused(this, false);
        GameInstance.UI.HudController.SetTopbarVisible(true);
        mSequence.Disposable = null;
        mModel.Clear();
        if (mPending == null)
            return;
        GameInstance.Model.Alert.ShowToast(mPending.DrinkTid != 0
            ? Localize.Format("RecipeLab_FoundTitle", GameInstance.Model.Drink.GetName(mPending.DrinkTid)) : mPending.Hint);
        mPending = null;
        mStage.Abort(mModel.Temp, mModel.Sequence);
    }

    protected override void OnLanguageChanged()
    {
        mStage.RefreshLanguage();
        Refresh();
    }

    #region 재료

    private void SetTemp(eDrinkTempType temp)
    {
        mModel.SetTemp(temp);
        mStage.ShowIdle(temp, mModel.Sequence);
        if (temp == eDrinkTempType.Ice)
            Play(mStage.PlayIce(mModel.Sequence), null);
        else
            mSequence.Disposable = null;
        Refresh();
    }

    private void OnClickIngredient(int tid)
    {
        switch (mModel.Tap(tid))
        {
            case eRecipeLabInput.Added:
                Play(mStage.PlayPour(mModel.Temp, mModel.Sequence), null);
                break;
            case eRecipeLabInput.Removed:
                mSequence.Disposable = null;
                mStage.ShowIdle(mModel.Temp, mModel.Sequence);
                break;
            case eRecipeLabInput.Full:
                GameInstance.Model.Alert.ShowRefusal(Localize.Format("RecipeLab_InputFull", RecipeLabModel.MAX_INPUT_COUNT));
                break;
            case eRecipeLabInput.NoStock:
                GameInstance.Model.Alert.ShowRefusal(Localize.Get("Common_NoStock"));
                break;
        }
        Refresh();
    }

    private void ClearCup()
    {
        mSequence.Disposable = null;
        mModel.Clear();
        mStage.ShowIdle(mModel.Temp, mModel.Sequence);
        Refresh();
    }

    // 다음 재료를 빨리 눌러도 되도록, 새 연출이 시작되면 앞의 것은 끊는다.
    private void Play(IObservable<Unit> sequence, Action onComplete) =>
        mSequence.Disposable = sequence.Subscribe(_ => { }, () => onComplete?.Invoke());

    #endregion

    #region 만들기

    private void OnClickMake()
    {
        mPending = mModel.Make();
        if (mPending == null)
        {
            // 보고 있는 사이 조리실이 재료를 먼저 썼다.
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("RecipeLab_LackStock"));
            return;
        }
        Refresh();
        Play(mStage.PlayStudy(mModel.Temp, mModel.Sequence, mPending.DrinkTid), ShowResult);
    }

    private void ShowResult()
    {
        if (mPending == null)
            return;
        var result = mPending;
        mPending = null;
        mSequence.Disposable = null;
        mStage.Abort(mModel.Temp, mModel.Sequence);

        bool isFound = result.DrinkTid != 0;
        mResultRoot.SetActive(true);
        mResultIcon.Set(isFound ? DrinkPortrait.Get(result.DrinkTid) : GameIcons.Get("lab_steam"));
        if (isFound)
        {
            string price = TextFormat.Gold(GameInstance.Model.Business.GetSalePrice(result.DrinkTid));
            mTextResultTitle.SetTextEx(Localize.Format("RecipeLab_FoundTitle", GameInstance.Model.Drink.GetName(result.DrinkTid)));
            mTextResultBody.SetTextEx(Localize.Format("RecipeLab_FoundBody", price));
        }
        else
        {
            mTextResultTitle.SetTextEx(Localize.Get("RecipeLab_MissTitle"));
            mTextResultBody.SetTextEx(result.ReturnedTids.Count > 0 ? $"{result.Hint}\n{GetReturnedText(result.ReturnedTids)}" : result.Hint);
        }
        mBtnBook.gameObject.SetActive(isFound);
        mBtnBook.Set(Localize.Get("RecipeLab_BtnBook"), () => LobbyNavigator.OpenBook(eBookType.Drink, result.DrinkTid));
        mBtnContinue.Set(Localize.Get("RecipeLab_BtnContinue"), () =>
        {
            mResultRoot.SetActive(false);
            ClearCup();
        });
        Refresh();
    }

    // "돌려받은 재료: 우유 1개, 딸기 1개"
    private static string GetReturnedText(List<int> tids) => Localize.Format("RecipeLab_Returned", string.Join(", ",
        tids.GroupBy(tid => tid).Select(g => $"{GameInstance.Model.Storage.GetName(g.Key)} {Localize.Format("Common_Count", g.Count())}")));

    #endregion

    private void Refresh()
    {
        if (mIngredients == null)
            return;

        int ticket = GameInstance.Model.Item.Ticket;
        mTextTicket.SetTextEx(Localize.Format("RecipeLab_TicketCount", ticket));
        mTextTicket.color = ticket > 0 ? UIColors.TEXT : UIColors.WARN;

        var storage = GameInstance.Model.Storage;
        mCells.Show(mIngredients, (cell, row) =>
        {
            int inCup = mModel.CountOf(row.Tid);
            int stock = storage.GetCount(row.Tid);
            cell.Set(storage.GetIcon(row.Tid), RecipeLabModel.GetShortName(row), () => OnClickIngredient(row.Tid), inCup > 0);
            cell.SetCount(row.IsInfinite ? string.Empty : stock.ToString());
            cell.SetDim(!row.IsInfinite && stock == 0);
            cell.SetIconText(inCup > 1 ? $"×{inCup}" : string.Empty);
        });

        var note = mModel.GetNote(out int knownTid);
        mStage.SetNoteMessage(note == eRecipeLabNote.Known ? Localize.Format("RecipeLab_NoteKnown", GameInstance.Model.Drink.GetName(knownTid))
            : note == eRecipeLabNote.Tried ? Localize.Get("RecipeLab_NoteTried")
            : note == eRecipeLabNote.New ? Localize.Get("RecipeLab_NoteQuestion") : string.Empty);

        mBtnClear.Set(Localize.Get("RecipeLab_BtnClear"), ClearCup, mModel.IsEmpty ? string.Empty : null);
        mBtnMake.Set(Localize.Get("RecipeLab_BtnMake"), OnClickMake,
            note == eRecipeLabNote.Empty ? Localize.Get("RecipeLab_NoteEmpty")
            : note == eRecipeLabNote.Known ? Localize.Get("RecipeLab_AlreadyKnown")
            : ticket < 1 ? Localize.Get("RecipeLab_NoTicket") : null);
        mCostRoot.SetActive(!mModel.IsEmpty);
        mTextCost.SetTextEx(Localize.Format("RecipeLab_Cost", mModel.CostCount));
    }
}
