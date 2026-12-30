using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 오븐에서 구울 것을 정하는 창(프리팹 UI_Popup_BreadSelect). 빵 → 추가 재료 → 개수 순서로 고르고, 마지막 [이 빵 굽기]에서 한꺼번에 정해진다.
// 배운 빵만 구울 수 있고, 모르는 빵은 찍찍이의 레시피로 보낸다. 굽는 중에 바꾸면 지금 굽는 것이 끝난 다음부터 바뀐다.
public class UIPopupBreadSelect : UIWndBase, IUIParam<UIPopupBreadSelect.Param>
{
    public struct Param
    {
        public int PlacementId;
    }

    private enum eStep
    {
        Bread,
        Extra,
        Quantity,
    }

    private const float REFRESH_SECONDS = 0.25f;
    private static readonly Color STEP_ON = new Color32(0xFF, 0xF1, 0xD0, 0xFF);
    private static readonly Color STEP_OFF = new Color32(0x8A, 0x6A, 0x4A, 0xFF);
    // 개수 버튼이 바꾸는 수(최소 / -5 / -1 / +1 / +5 / 최대). 최소와 최대는 범위 끝에서 멈추는 큰 값이다.
    private static readonly int[] QUANTITY_STEPS = { -9999, -5, -1, 1, 5, 9999 };

    [Header("Strip")]
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [Tooltip("앞뒤 오븐으로 넘기는 화살표. 오븐이 한 대면 숨긴다.")]
    [SerializeField] private UIButtonEx mBtnPrev;
    [SerializeField] private UIButtonEx mBtnNext;
    [SerializeField] private TextMeshProUGUI mTextState;
    [Tooltip("빵 / 재료 / 개수 순서.")]
    [SerializeField] private UIButtonEx[] mStepButtons;
    [SerializeField] private TextMeshProUGUI[] mStepTexts;
    [SerializeField] private GameObject[] mStepLines;

    [Header("List (빵·재료)")]
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIBreadRow mRowTemplate;

    [Header("Quantity")]
    [SerializeField] private GameObject mQuantityRoot;
    [SerializeField] private TextMeshProUGUI mTextQuantity;
    [SerializeField] private TextMeshProUGUI mTextMax;
    [SerializeField] private UIDoughCell mDoughTemplate;
    [Tooltip("최소 / -5 / -1 / +1 / +5 / 최대 순서.")]
    [SerializeField] private UIButtonEx[] mQuantityButtons;
    [SerializeField] private UIButtonEx mBtnLess;
    [SerializeField] private UIButtonEx mBtnMore;

    [Header("Info (빵·개수)")]
    [SerializeField] private GameObject mInfoRoot;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPrice;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [Tooltip("위에서부터 세 줄. 단계마다 내용이 다르다.")]
    [SerializeField] private UIInfoRow[] mInfoRows;
    [SerializeField] private UIActionButton mBtnNextStep;

    [Header("Info (재료)")]
    [SerializeField] private GameObject mExtraRoot;
    [SerializeField] private TextMeshProUGUI mTextExtraTitle;
    [SerializeField] private UIInfoRow mSlotTemplate;
    [SerializeField] private TextMeshProUGUI mTextTraits;
    [SerializeField] private UIInfoRow mRowExtraPrice;

    private UITemplateList<UIBreadRow> mRows;
    private UITemplateList<UIDoughCell> mDoughs;
    private UITemplateList<UIInfoRow> mSlots;
    private List<DessertRow> mBreads = new List<DessertRow>();
    private OvenData mOven;
    private int mPlacementId;

    private eStep mStep;
    private int mSelectedTid;
    private readonly List<int> mExtras = new List<int>();
    private int mQuantity;

    private DessertRow SelectedBread => mBreads.First(b => b.Tid == mSelectedTid);
    private bool IsSelectedKnown => GameInstance.Model.RecipeBook.IsDiscovered(mSelectedTid);

    public override eUIType GetUIType() => eUIType.PopupBreadSelect;

    public override void Init()
    {
        base.Init();
        mRows = new UITemplateList<UIBreadRow>(mRowTemplate);
        mDoughs = new UITemplateList<UIDoughCell>(mDoughTemplate);
        mSlots = new UITemplateList<UIInfoRow>(mSlotTemplate);
        mBtnPrev.OnSubscribeOnClick(() => MoveOven(-1)).AddTo(this);
        mBtnNext.OnSubscribeOnClick(() => MoveOven(1)).AddTo(this);
        for (int i = 0; i < mStepButtons.Length; i++)
        {
            var step = (eStep)i;
            mStepButtons[i].OnSubscribeOnClick(() => SetStep(step)).AddTo(this);
        }
        for (int i = 0; i < mQuantityButtons.Length; i++)
        {
            int amount = QUANTITY_STEPS[i];
            mQuantityButtons[i].OnSubscribeOnClick(() => ChangeQuantity(amount)).AddTo(this);
        }
        mBtnLess.OnSubscribeOnClick(() => ChangeQuantity(-1)).AddTo(this);
        mBtnMore.OnSubscribeOnClick(() => ChangeQuantity(1)).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
    }

    public void Set(Param param) => mPlacementId = param.PlacementId;

    public override void Open()
    {
        base.Open();
        mOven = GameInstance.Model.Oven.Get(mPlacementId);
        if (mOven == null)
        {
            SelfClose();
            return;
        }

        // 배운 빵을 앞에 둔다.
        mBreads = GameInstance.Table.GetTable<DessertRow>().All.Values
            .OrderBy(b => GameInstance.Model.RecipeBook.IsDiscovered(b.Tid) ? 0 : 1).ThenBy(b => b.SortOrder).ToList();
        LoadOven();
    }

    protected override void OnLanguageChanged() => Refresh();

    #region 조작

    // 오븐에 정해 둔 빵·재료·개수에서 시작한다.
    private void LoadOven()
    {
        mSelectedTid = mOven.Bread?.Tid ?? mBreads[0].Tid;
        mExtras.Clear();
        mExtras.AddRange(GameInstance.Model.Bread.GetExtras(mOven.BreadTid.Value));
        mQuantity = mOven.Quantity.Value;
        SetStep(eStep.Bread);
    }

    private void MoveOven(int step)
    {
        var ovens = GameInstance.Model.Oven.Ovens.ToList();
        int index = ovens.IndexOf(mOven);
        if (index < 0)
        {
            SelfClose();
            return;
        }
        mOven = ovens[(index + step + ovens.Count) % ovens.Count];
        LoadOven();
    }

    private void SetStep(eStep step)
    {
        if (step != eStep.Bread && !IsSelectedKnown)
        {
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("Oven_Unknown"));
            return;
        }
        mStep = step;
        mScroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    private void SelectBread(DessertRow bread)
    {
        mSelectedTid = bread.Tid;
        // 이 빵에 원래 들어가는 가공품은 추가 재료로 넣을 수 없다.
        mExtras.Remove(bread.ProcessedTid);
        Refresh();
    }

    private void ToggleExtra(int tid)
    {
        if (mExtras.Remove(tid))
        {
            Refresh();
            return;
        }

        if (GameInstance.Model.Storage.GetCount(tid) == 0)
            GameInstance.Model.Alert.ShowRefusal(Localize.Get("Oven_ExtraNone"));
        else if (mExtras.Count >= Balance.BreadExtraMax)
            GameInstance.Model.Alert.ShowRefusal(Localize.Format("Oven_ExtraFull", Balance.BreadExtraMax));
        else
            AddExtra(tid);
        Refresh();
    }

    private void AddExtra(int tid)
    {
        var sorted = BreadModel.SortExtras(mExtras.Append(tid));
        mExtras.Clear();
        mExtras.AddRange(sorted);
    }

    private void ChangeQuantity(int amount)
    {
        mQuantity = Mathf.Clamp(mQuantity + amount, 1, mOven.MaxQuantity);
        Refresh();
    }

    private void Bake()
    {
        bool isBaking = mOven.IsBaking;
        if (!GameInstance.Model.Oven.SetBread(mOven, mSelectedTid, mExtras, mQuantity))
            return;
        GameInstance.Model.Alert.ShowToast(Localize.Format(isBaking ? "Oven_ToastNext" : "Oven_ToastSet", BreadModel.GetName(mSelectedTid, mExtras)));
        SelfClose();
        GameInstance.Sound.PlayUI(eUISound.Get);
    }

    #endregion

    #region 표시

    private void Refresh()
    {
        if (mOven == null)
            return;

        RefreshStrip();
        mScroll.gameObject.SetActive(mStep != eStep.Quantity);
        mQuantityRoot.SetActive(mStep == eStep.Quantity);
        mInfoRoot.SetActive(mStep != eStep.Extra);
        mExtraRoot.SetActive(mStep == eStep.Extra);
        switch (mStep)
        {
            case eStep.Bread: RefreshBread(); break;
            case eStep.Extra: RefreshExtra(); break;
            case eStep.Quantity: RefreshQuantity(); break;
        }
    }

    private void RefreshStrip()
    {
        var bread = GameInstance.Model.Bread;
        var ovens = GameInstance.Model.Oven.Ovens.ToList();
        mTextTitle.SetTextEx(Localize.Format("Card_OvenTitle", ovens.IndexOf(mOven) + 1));
        mBtnPrev.gameObject.SetActive(ovens.Count > 1);
        mBtnNext.gameObject.SetActive(ovens.Count > 1);
        // 좁은 자리라 추가 재료는 빼고 원래 빵 이름만 적는다.
        mTextState.SetTextEx(mOven.IsBaking
            ? Localize.Format("Card_OvenBaking", GameInstance.Model.Storage.GetName(bread.GetBaseTid(mOven.BakingTid)), TextFormat.Seconds(mOven.SecondsLeft))
            : mOven.Bread != null ? Localize.Format("Oven_Current", GameInstance.Model.Storage.GetName(mOven.Bread.Tid)) : Localize.Get("Card_OvenEmpty"));

        for (int i = 0; i < mStepTexts.Length; i++)
        {
            mStepTexts[i].color = i == (int)mStep ? STEP_ON : STEP_OFF;
            mStepLines[i].SetActive(i == (int)mStep);
        }
    }

    private void RefreshBread()
    {
        var storage = GameInstance.Model.Storage;
        mRows.Show(mBreads, (row, bread) =>
        {
            bool isKnown = GameInstance.Model.RecipeBook.IsDiscovered(bread.Tid);
            row.Set(storage.GetName(bread.Tid), isKnown ? GetNeedText(bread) : Localize.Get("Oven_Unknown"), bread.Tid == mSelectedTid, !isKnown, () => SelectBread(bread));
        });

        var selected = SelectedBread;
        int stock = storage.GetCount(selected.ProcessedTid);
        ShowInfo(storage.GetName(selected.Tid), GameInstance.Model.Business.GetSalePrice(selected.Tid), IsSelectedKnown ? selected.Desc : Localize.Get("Oven_UnknownInfo"));
        mInfoRows[0].Set(Localize.Get("Oven_NeedOne"), GetNeedText(selected), UIColors.WHITE);
        mInfoRows[1].Set(Localize.Get("Side_Storage"), Localize.Format("Common_Count", stock), stock == 0 ? UIColors.ORANGE_LIGHT : UIColors.WHITE);
        mInfoRows[2].Set(Localize.Get("Oven_Trait"), BreadModel.GetTagText(selected, Enumerable.Empty<int>()), UIColors.WHITE);

        if (IsSelectedKnown)
            mBtnNextStep.Set(Localize.Get("Oven_BtnExtra"), () => SetStep(eStep.Extra));
        else
            mBtnNextStep.Set(Localize.Get("Oven_BtnRecipe"), () => LobbyNavigator.OpenShopItem(eZzikTab.Recipe, mSelectedTid));
    }

    private void RefreshExtra()
    {
        var storage = GameInstance.Model.Storage;
        var business = GameInstance.Model.Business;
        mRows.Show(BreadModel.GetUsableExtras(SelectedBread), (row, extra) =>
        {
            int stock = storage.GetCount(extra.Tid);
            row.Set(storage.GetName(extra.Tid), Localize.Format("Oven_ExtraInfo", TextFormat.Gold(business.ApplySaleRate(extra.Value)), stock),
                mExtras.Contains(extra.Tid), stock == 0, () => ToggleExtra(extra.Tid));
        });

        mTextExtraTitle.SetTextEx(Localize.Format("Oven_ExtraCount", mExtras.Count, Balance.BreadExtraMax));
        mSlots.Show(Balance.BreadExtraMax, (slot, i) =>
        {
            if (i < mExtras.Count)
                slot.Set(storage.GetName(mExtras[i]), Localize.Format("Oven_ExtraValue", TextFormat.Gold(business.ApplySaleRate(BreadModel.GetExtraValue(mExtras[i])))), UIColors.ORANGE_LIGHT);
            else
                slot.Set(Localize.Get("Oven_ExtraEmpty"), string.Empty);
        });
        mTextTraits.SetTextEx(BreadModel.GetTagText(SelectedBread, mExtras));
        mRowExtraPrice.Set(Localize.Get("Card_Price"), TextFormat.Gold(SelectedPrice), UIColors.WHITE);
        mBtnNextStep.Set(Localize.Get("Oven_BtnQuantity"), () => SetStep(eStep.Quantity));
    }

    private void RefreshQuantity()
    {
        int max = mOven.MaxQuantity;
        mTextQuantity.SetTextEx(Localize.Format("Common_Count", mQuantity));
        mTextMax.SetTextEx(Localize.Format("Oven_QuantityMax", max, mOven.TrayCount.Value, OvenModel.TrayLimit));
        mDoughs.Show(max, (cell, i) => cell.Set(i < mQuantity));

        int makeable = BreadModel.GetMakeableCount(SelectedBread, mExtras);
        ShowInfo(BreadModel.GetName(mSelectedTid, mExtras), SelectedPrice, BreadModel.GetTagText(SelectedBread, mExtras));
        mInfoRows[0].Set(Localize.Get("Oven_Extra"), mExtras.Count > 0 ? BreadModel.GetExtraText(mExtras, 2) : Localize.Get("Common_None"), UIColors.WHITE);
        mInfoRows[1].Set(Localize.Get("Oven_Makeable"), Localize.Format("Common_Count", makeable), makeable < mQuantity ? UIColors.ORANGE_LIGHT : UIColors.WHITE);
        mInfoRows[2].Set(Localize.Get("Oven_BakeTime"), TextFormat.Seconds(Balance.BakeTime), UIColors.WHITE);

        bool isSame = mQuantity == mOven.Quantity.Value && mOven.BreadTid.Value != 0
            && GameInstance.Model.Bread.Find(mSelectedTid, mExtras) == mOven.BreadTid.Value;
        mBtnNextStep.Set(Localize.Get("Oven_BtnBake"), Bake, isSame ? Localize.Get("Oven_AlreadySet") : null);
    }

    private void ShowInfo(string breadName, int price, string desc)
    {
        mIcon.Set(GameInstance.Model.Storage.GetIcon(mSelectedTid), !IsSelectedKnown);
        mTextName.SetTextEx(breadName);
        mTextPrice.SetTextEx(TextFormat.Gold(price));
        mTextDesc.SetTextEx(desc);
    }

    private int SelectedPrice => GameInstance.Model.Business.ApplySaleRate(BreadModel.GetPrice(mSelectedTid, mExtras));

    // "버터 1개" (빵 1개에 드는 양)
    private static string GetNeedText(DessertRow bread) =>
        $"{GameInstance.Model.Storage.GetName(bread.ProcessedTid)} {Localize.Format("Common_Count", Mathf.Max(1, bread.ProcessedCount))}";

    #endregion
}
