using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 가공섬 "레시피 연구소" 팝업(프리팹 UI_Popup_RecipeLab). 연구소 직원 꾸리와 함께 새 음료 레시피를 개발한다.
// 2026-12: R&D "G 레시피 연구 노트" 연출 적용(Docs/GameDesign/RecipeLabNoteDirectionPlan.md).
// - 중앙 컵 / 우측 연구 노트 / 하단 온도 + 재료 버튼 + 초기화·투입 다시 보기·제작하기.
// - 재료 버튼을 누르면 바로 투입(중복 포함 최대 9회). 첫 투입 후 온도 고정, 취소는 전체 초기화(빈 HOT)만.
// - 제작하기 → 확인 → 노트 확대·스케치·음료 완성·도장 연출 → 결과(최초 ★ / 재발견 √ / 일치 없음).
// - 아직 발견하지 않은 레시피와 일치할 때만 레시피 개발권(1002) 1장 + 재료(+ICE 레시피 얼음)를 소모하고 도감에 등록한다.
// - 투입 다시 보기는 연출만 다시 재생한다(소모·발견 없음).
public class UIPopupRecipeLab : UIWndBase, IUIParam<UIPopupRecipeLab.Param>
{
    public struct Param
    {
    }

    private const int RECIPE_BOOK_ITEM_TID = 1002;
    private const float NOTICE_SECONDS = 2.5f;

    private const string NPC_LINE_DEFAULT = "RecipeLab_NpcDefault";
    private const string NPC_LINE_ANALYZING = "RecipeLab_NpcAnalyzing";

    [Header("NPC")]
    [SerializeField] private TextMeshProUGUI mTextNpcLine;

    [Header("Stage")]
    [SerializeField] private UIRecipeLabStage mStage;

    [Header("Temperature")]
    [SerializeField] private UIButtonEx mBtnHot;
    [SerializeField] private UIButtonEx mBtnIce;
    [SerializeField] private GameObject mHotSelectedMark;
    [SerializeField] private GameObject mIceSelectedMark;

    [Header("Ingredients")]
    [SerializeField] private UIRecipeLabIngredientButton mIngredientTemplate;
    [SerializeField] private RectTransform mIngredientRoot;
    [SerializeField] private TextMeshProUGUI mTextInputCount;
    [SerializeField] private TextMeshProUGUI mTextBaseTags;
    [SerializeField] private UIButtonEx mBtnDevelop;
    [SerializeField] private UIButtonEx mBtnClear;
    [SerializeField] private UIButtonEx mBtnReplay;

    [Header("Known Recipes")]
    [SerializeField] private UIScrollEx mKnownScrollEx;
    [SerializeField] private GameObject mKnownRowPrefab;
    [SerializeField] private TextMeshProUGUI mTextRecipeBookCount;
    [SerializeField] private TextMeshProUGUI mTextDiscoveredCount;

    [Header("Confirm")]
    [SerializeField] private GameObject mConfirmRoot;
    [SerializeField] private UIButtonEx mBtnConfirmOk;
    [SerializeField] private UIButtonEx mBtnConfirmCancel;

    [Header("Result")]
    [SerializeField] private UIDrinkCraftResult mCraftResult;   // 최초 발견(음료 완성 → 픽업대/폐기)
    [SerializeField] private GameObject mResultRoot;            // 재발견/발견 실패
    [SerializeField] private TextMeshProUGUI mTextResultTitle;
    [SerializeField] private TextMeshProUGUI mTextResultMessage;
    [SerializeField] private TextMeshProUGUI mTextResultBadge;
    [SerializeField] private RawImage mImgResultDrink;
    [SerializeField] private UIButtonEx mBtnResultBack;

    [Header("Help")]
    [SerializeField] private UIButtonEx mBtnHelp;
    [SerializeField] private GameObject mHelpRoot;
    [SerializeField] private GameObject[] mHelpPages;
    [SerializeField] private TextMeshProUGUI mTextHelpPage;
    [SerializeField] private UIButtonEx mBtnHelpPrev;
    [SerializeField] private UIButtonEx mBtnHelpNext;
    [SerializeField] private UIButtonEx mBtnHelpClose;

    [Header("Notice")]
    [SerializeField] private TextMeshProUGUI mTextNotice;

    private readonly RecipeLabModel mModel = new();
    private readonly List<UIRecipeLabIngredientButton> mIngredientButtons = new();

    private int mHelpPageIndex;
    private bool mIsModelSubscribed;
    private bool mIsBusy;

    // 연출이 끝나면 보여줄 결과. 연출 도중 팝업을 닫았다 열어도 결과를 잃지 않도록 필드로 들고 있는다.
    private eRecipeLabOutcome mPendingOutcome = eRecipeLabOutcome.None;
    private int mPendingDrinkTid;
    private PickupDrinkData mPendingDrink;

    private readonly SerialDisposable mNoticeDisposable = new SerialDisposable();
    private readonly SerialDisposable mSequenceDisposable = new SerialDisposable();

    public override eUIType GetUIType() => eUIType.PopupRecipeLab;

    public override void Init()
    {
        base.Init();

        mStage.Init();
        mCraftResult.Init(OnClickStoreResult, OnClickDiscardResult);
        mKnownScrollEx.Init(mKnownRowPrefab);

        mBtnHot.OnSubscribeOnClick(() => OnClickTemp(CTable.eDrinkTempType.Hot)).AddTo(this);
        mBtnIce.OnSubscribeOnClick(() => OnClickTemp(CTable.eDrinkTempType.Ice)).AddTo(this);
        mBtnDevelop.OnSubscribeOnClick(OnClickDevelop).AddTo(this);
        mBtnClear.OnSubscribeOnClick(OnClickReset).AddTo(this);
        mBtnReplay.OnSubscribeOnClick(OnClickReplay).AddTo(this);

        mBtnConfirmOk.OnSubscribeOnClick(OnClickConfirmOk).AddTo(this);
        mBtnConfirmCancel.OnSubscribeOnClick(() => mConfirmRoot.SetActive(false)).AddTo(this);
        mBtnResultBack.OnSubscribeOnClick(OnClickResultBack).AddTo(this);

        mBtnHelp.OnSubscribeOnClick(OpenHelp).AddTo(this);
        mBtnHelpPrev.OnSubscribeOnClick(() => ShowHelpPage(mHelpPageIndex - 1)).AddTo(this);
        mBtnHelpNext.OnSubscribeOnClick(() => ShowHelpPage(mHelpPageIndex + 1)).AddTo(this);
        mBtnHelpClose.OnSubscribeOnClick(() => mHelpRoot.SetActive(false)).AddTo(this);

        mNoticeDisposable.AddTo(this);
        mSequenceDisposable.AddTo(this);
    }

    // 연출 도중 팝업을 닫으면 연출을 끊고 화면을 원상 복구한다(결과는 mPendingOutcome으로 보존).
    private void OnDisable()
    {
        if (!mIsBusy) return;

        mSequenceDisposable.Disposable = null;
        mIsBusy = false;
        // 앱 종료·GameInstance 재시작으로 꺼지는 경우에는 테이블이 이미 없을 수 있다.
        if (mStage != null && GameInstance.Table != null) mStage.Abort(mModel.Temp, mModel.Sequence);
    }

    public override void Open()
    {
        base.Open();

        SubscribeModelOnce();
        BuildIngredientButtonsOnce();

        mConfirmRoot.SetActive(false);
        mHelpRoot.SetActive(false);
        mTextNotice.SetTextEx(string.Empty);

        // 연출 도중 닫았다면 바로 결과를 보여 주고, 결과를 띄운 채 닫았다면 그대로 다시 보여 준다.
        if (mPendingOutcome != eRecipeLabOutcome.None)
        {
            ShowOutcome();
        }
        else if (mCraftResult.Drink != null)
        {
            mCraftResult.Show(mCraftResult.Drink, Localize.Get("RecipeLab_BadgeNew"), GameInstance.Model.Delivery.FindEmptyPickupSlot() >= 0);
            mCraftResult.SetPaintedDrink(mStage.DiscoveredDrink);
        }
        else
        {
            mCraftResult.Hide();
            mResultRoot.SetActive(false);
            ResetSession();
        }

        RefreshKnownRecipes();
    }

    public void Set(Param param)
    {
    }

    protected override void OnLanguageChanged()
    {
        foreach (var button in mIngredientButtons) button.RefreshName();
        mStage.RefreshLanguage();
        // 연출 중이면 진행 중인 그림을 덮지 않는다(노트 줄은 다음 프레임 그리기에서 새 언어로 갱신).
        if (!mIsBusy) mStage.ShowIdle(mModel.Temp, mModel.Sequence);
        RefreshAll();
        RefreshKnownRecipes();
    }

    // Init()이 GameInstance 모델 준비 이전에 불릴 수 있어, 모델 구독은 첫 Open에서 1회만 건다.
    private void SubscribeModelOnce()
    {
        if (mIsModelSubscribed) return;
        mIsModelSubscribed = true;

        var recipeBook = GameInstance.Model.Item.Get(RECIPE_BOOK_ITEM_TID);
        if (recipeBook != null)
        {
            recipeBook.Count
                .Subscribe(_ => RefreshRecipeBookCount())
                .AddTo(this);
        }
    }

    // 재료 버튼은 테이블(DrinkIngredient.csv, 얼음 제외) 순서대로 만든다. 테이블이 필요해 첫 Open에서 1회만.
    private void BuildIngredientButtonsOnce()
    {
        if (mIngredientButtons.Count > 0) return;

        mIngredientTemplate.gameObject.SetActive(false);
        var table = GameInstance.Table.GetTable<CTable.DrinkIngredientRow>();
        if (table == null) return;

        foreach (var row in table.All.Values.OrderBy(r => r.Tid))
        {
            if (row.Tid == DrinkModel.ICE_INGREDIENT_TID)
                continue;

            var button = Instantiate(mIngredientTemplate, mIngredientRoot);
            button.name = $"Ingredient_{row.Tid}";
            button.gameObject.SetActive(true);
            button.Init(row.Tid, OnClickIngredient);
            mIngredientButtons.Add(button);

            // 팝업을 열어 둔 사이 재료가 들어오거나 나가도 버튼 활성 상태를 맞춘다.
            var data = GameInstance.Model.Ingredient.Get(row.Tid);
            if (data != null)
            {
                data.Count
                    .Skip(1)
                    .Where(_ => isActiveAndEnabled)
                    .Subscribe(_ => RefreshIngredientButtons())
                    .AddTo(this);
            }
        }
    }

    #region Input

    private void OnClickTemp(CTable.eDrinkTempType temp)
    {
        if (mIsBusy) return;

        if (!mModel.TrySetTemp(temp))
        {
            ShowNotice(Localize.Get("RecipeLab_TempLocked"));
            return;
        }

        RefreshAll();
        mStage.ShowIdle(mModel.Temp, mModel.Sequence);   // 노트 온도 라벨·빈 잔 교체
        if (temp == CTable.eDrinkTempType.Ice)
            RunSequence(mStage.PlayIce(mModel.Sequence), null);
    }

    private void OnClickIngredient(int ingredientTid)
    {
        if (mIsBusy) return;

        if (mModel.IsFull)
        {
            ShowNotice(Localize.Format("RecipeLab_InputFull", RecipeLabModel.MAX_INPUT_COUNT));
            return;
        }

        if (GetRemain(ingredientTid) <= 0 || !mModel.TryAdd(ingredientTid))
            return;

        RunSequence(mStage.PlayPour(mModel.Temp, mModel.Sequence), null);
    }

    private void OnClickReset()
    {
        if (mIsBusy) return;
        ResetSession();
    }

    private void OnClickReplay()
    {
        if (mIsBusy || mModel.IsEmpty) return;
        RunSequence(mStage.PlayReplay(mModel.Temp, mModel.Sequence), null);
    }

    private void ResetSession()
    {
        mModel.Reset();
        mStage.ShowIdle(mModel.Temp, mModel.Sequence);
        RefreshAll();
    }

    // 무한 재료는 항상 투입 가능, 그 외는 보유 수량 - 이미 투입한 수량.
    private int GetRemain(int ingredientTid)
    {
        var row = GameInstance.Table.Get<CTable.DrinkIngredientRow>(ingredientTid);
        if (row != null && row.IsInfinite)
            return int.MaxValue;

        int owned = GameInstance.Model.Ingredient.Get(ingredientTid)?.Count.Value ?? 0;
        return owned - mModel.CountOf(ingredientTid);
    }

    private void RunSequence(IObservable<Unit> sequence, Action onComplete)
    {
        mIsBusy = true;
        RefreshAll();

        mSequenceDisposable.Disposable = sequence.Subscribe(
            _ => { },
            ex =>
            {
                Logger.Error($"[UIPopupRecipeLab] 연출 오류: {ex}");
                FinishSequence(onComplete);
            },
            () => FinishSequence(onComplete));
    }

    private void FinishSequence(Action onComplete)
    {
        mIsBusy = false;
        RefreshAll();
        onComplete?.Invoke();
    }

    #endregion

    #region Refresh

    private void RefreshAll()
    {
        bool isHot = mModel.Temp == CTable.eDrinkTempType.Hot;
        if (mHotSelectedMark != null) mHotSelectedMark.SetActive(isHot);
        if (mIceSelectedMark != null) mIceSelectedMark.SetActive(!isHot);

        bool idle = !mIsBusy;
        mBtnHot.interactable = idle && !mModel.IsTempLocked;
        mBtnIce.interactable = idle && !mModel.IsTempLocked;
        mBtnDevelop.interactable = idle && !mModel.IsEmpty;
        mBtnReplay.interactable = idle && !mModel.IsEmpty;
        mBtnClear.interactable = idle;
        mBtnHelp.interactable = idle;

        RefreshIngredientButtons();

        mTextInputCount.SetTextEx(Localize.Format("RecipeLab_InputCount", mModel.Count, RecipeLabModel.MAX_INPUT_COUNT));
        mTextBaseTags.SetTextEx(DrinkCraftHelper.BuildTagText(mModel.Sequence));
        RefreshNpcLine();
    }

    private void RefreshIngredientButtons()
    {
        bool idle = !mIsBusy;
        foreach (var button in mIngredientButtons)
        {
            int selected = mModel.CountOf(button.Tid);
            button.Refresh(selected, idle && !mModel.IsFull && GetRemain(button.Tid) > 0);
        }
    }

    // 이미 개발한 조합을 올려 두면 꾸리가 미리 알려 준다(같은 조합을 다시 시도하지 않도록).
    private void RefreshNpcLine()
    {
        // 제작 연출 중에는 "분석 중" 대사를 유지한다.
        if (mIsBusy && mPendingOutcome != eRecipeLabOutcome.None)
        {
            mTextNpcLine.SetTextEx(Localize.Get(NPC_LINE_ANALYZING));
            return;
        }

        if (mModel.Evaluate(out int drinkTid) == eRecipeLabOutcome.AlreadyKnown)
        {
            mTextNpcLine.SetTextEx(Localize.Format("RecipeLab_NpcAlreadyKnown", GameInstance.Model.Drink.GetName(drinkTid)));
            return;
        }

        mTextNpcLine.SetTextEx(Localize.Get(NPC_LINE_DEFAULT));
    }

    private void RefreshKnownRecipes()
    {
        var discovered = GameInstance.Model.RecipeBook.GetDiscoveredTids()
            .Where(tid => GameInstance.Model.Drink.Get(tid) != null)
            .OrderBy(tid => tid)
            .Select(tid => new UIScrollDrinkRecipeData { DrinkTid = tid })
            .ToList();

        mKnownScrollEx.SetData(discovered);

        int total = GameInstance.Table.GetTable<CTable.DrinkRow>()?.All.Count ?? 0;
        mTextDiscoveredCount.SetTextEx(Localize.Format("RecipeLab_Discovered", discovered.Count, total));

        RefreshRecipeBookCount();
    }

    private void RefreshRecipeBookCount()
    {
        int bookCount = GameInstance.Model.Item.Get(RECIPE_BOOK_ITEM_TID)?.Count.Value ?? 0;
        mTextRecipeBookCount.SetTextEx(Localize.Format("RecipeLab_TicketCount", bookCount));
    }

    #endregion

    #region Develop

    private void OnClickDevelop()
    {
        if (mIsBusy || mModel.IsEmpty)
            return;

        if (!GameInstance.Model.Item.HasEnough(RECIPE_BOOK_ITEM_TID, 1))
        {
            ShowNotice(Localize.Get("RecipeLab_NoTicket"));
            return;
        }

        mConfirmRoot.SetActive(true);
    }

    private void OnClickConfirmOk()
    {
        mConfirmRoot.SetActive(false);
        if (mIsBusy || mModel.IsEmpty)
            return;

        var outcome = mModel.Evaluate(out int drinkTid);
        PickupDrinkData drink = null;

        if (outcome == eRecipeLabOutcome.Discovered)
        {
            // 새 레시피 — 이 시점에 소모/등록까지 확정하고, 결과는 연출이 끝난 뒤 보여 준다.
            var baseTids = mModel.Sequence.ToList();
            var required = DrinkCraftHelper.BuildRequiredIngredients(baseTids, GameInstance.Model.Drink.GetIceCount(drinkTid));
            if (DrinkCraftHelper.TryFindShortage(required, out string shortage))
            {
                ShowNotice(Localize.Format("RecipeLab_ShortageHint", shortage));
                return;
            }

            if (!GameInstance.Model.Item.HasEnough(RECIPE_BOOK_ITEM_TID, 1))
            {
                ShowNotice(Localize.Get("RecipeLab_NoTicket"));
                return;
            }

            DrinkCraftHelper.Consume(required);
            GameInstance.Model.Item.Consume(RECIPE_BOOK_ITEM_TID, 1);
            GameInstance.Model.RecipeBook.Discover(drinkTid);
            drink = PickupDrinkData.Create(drinkTid, mModel.Temp, baseTids, Array.Empty<int>());
        }

        mPendingOutcome = outcome;
        mPendingDrinkTid = drinkTid;
        mPendingDrink = drink;

        RunSequence(mStage.PlayStudy(mModel.Temp, mModel.Sequence, outcome != eRecipeLabOutcome.NotFound), ShowOutcome);
    }

    private void ShowOutcome()
    {
        var outcome = mPendingOutcome;
        var drink = mPendingDrink;
        string drinkName = GameInstance.Model.Drink.GetName(mPendingDrinkTid);

        mPendingOutcome = eRecipeLabOutcome.None;
        mPendingDrink = null;

        switch (outcome)
        {
            case eRecipeLabOutcome.Discovered:
                ResetSession();
                RefreshKnownRecipes();
                mCraftResult.Show(drink, Localize.Get("RecipeLab_BadgeNew"), GameInstance.Model.Delivery.FindEmptyPickupSlot() >= 0);
                mCraftResult.SetPaintedDrink(mStage.SnapshotDiscoveredDrink());
                break;

            case eRecipeLabOutcome.AlreadyKnown:
                ShowResult(Localize.Format("RecipeLab_AlreadyTitle", drinkName), Localize.Get("RecipeLab_AlreadyMessage"),
                    Localize.Get("RecipeLab_BadgeKnown"), mStage.FinalDrink);
                break;

            case eRecipeLabOutcome.NotFound:
                ShowResult(Localize.Get("RecipeLab_NotFoundTitle"), Localize.Get("RecipeLab_NotFoundMessage"), string.Empty, null);
                break;
        }
    }

    private void ShowResult(string title, string message, string badge, Texture drink)
    {
        mTextResultTitle.SetTextEx(title);
        mTextResultMessage.SetTextEx(message);
        mTextResultBadge.SetTextEx(badge);

        bool hasDrink = drink != null;
        mImgResultDrink.gameObject.SetActive(hasDrink);
        mImgResultDrink.texture = drink;

        mResultRoot.SetActive(true);
    }

    private void OnClickResultBack()
    {
        mResultRoot.SetActive(false);
        ResetSession();
    }

    private void OnClickStoreResult()
    {
        if (!GameInstance.Model.Delivery.TryStorePickup(mCraftResult.Drink))
        {
            ShowNotice(Localize.Get("Drink_PickupNoSpace"));
            return;
        }

        mCraftResult.Hide();
        RefreshAll();
    }

    private void OnClickDiscardResult()
    {
        mCraftResult.Hide();
        RefreshAll();
    }

    #endregion

    #region Help

    private void OpenHelp()
    {
        mHelpRoot.SetActive(true);
        ShowHelpPage(0);
    }

    private void ShowHelpPage(int index)
    {
        if (mHelpPages == null || mHelpPages.Length == 0) return;

        mHelpPageIndex = Mathf.Clamp(index, 0, mHelpPages.Length - 1);
        for (int i = 0; i < mHelpPages.Length; i++)
            mHelpPages[i].SetActive(i == mHelpPageIndex);

        mTextHelpPage.SetTextEx($"{mHelpPageIndex + 1} / {mHelpPages.Length}");
        mBtnHelpPrev.interactable = mHelpPageIndex > 0;
        mBtnHelpNext.interactable = mHelpPageIndex < mHelpPages.Length - 1;
    }

    #endregion

    private void ShowNotice(string message)
    {
        if (mTextNotice == null) return;

        mTextNotice.SetTextEx(message);
        mNoticeDisposable.Disposable = Observable.Timer(TimeSpan.FromSeconds(NOTICE_SECONDS))
            .Subscribe(_ => mTextNotice.SetTextEx(string.Empty));
    }
}
