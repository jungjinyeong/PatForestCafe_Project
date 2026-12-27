using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 오븐에서 구울 빵을 고르는 창(프리팹 UI_Popup_BreadSelect). 배운 빵만 구울 수 있고, 모르는 빵은 찍찍이의 레시피로 보낸다.
// 굽는 중에 바꾸면 지금 굽는 것이 끝난 다음부터 바뀐다.
public class UIPopupBreadSelect : UIWndBase, IUIParam<UIPopupBreadSelect.Param>
{
    public struct Param
    {
        public int PlacementId;
    }

    private const float REFRESH_SECONDS = 0.25f;

    [Header("Strip")]
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [Tooltip("앞뒤 오븐으로 넘기는 화살표. 오븐이 한 대면 숨긴다.")]
    [SerializeField] private UIButtonEx mBtnPrev;
    [SerializeField] private UIButtonEx mBtnNext;
    [SerializeField] private TextMeshProUGUI mTextTray;
    [SerializeField] private TextMeshProUGUI mTextState;

    [Header("List")]
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIBreadRow mRowTemplate;

    [Header("Info")]
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPrice;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [SerializeField] private UIInfoRow mRowNeed;
    [SerializeField] private UIInfoRow mRowStock;
    [SerializeField] private UIInfoRow mRowBake;
    [SerializeField] private UIActionButton mBtnBake;

    private UITemplateList<UIBreadRow> mRows;
    private List<DessertRow> mBreads = new List<DessertRow>();
    private OvenData mOven;
    private int mPlacementId;
    private int mSelectedTid;

    public override eUIType GetUIType() => eUIType.PopupBreadSelect;

    public override void Init()
    {
        base.Init();
        mRows = new UITemplateList<UIBreadRow>(mRowTemplate);
        mBtnPrev.OnSubscribeOnClick(() => MoveOven(-1)).AddTo(this);
        mBtnNext.OnSubscribeOnClick(() => MoveOven(1)).AddTo(this);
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
        SelectCurrentBread();
    }

    protected override void OnLanguageChanged() => Refresh();

    private void SelectCurrentBread()
    {
        mSelectedTid = mOven.BreadTid.Value != 0 ? mOven.BreadTid.Value : mBreads[0].Tid;
        mScroll.verticalNormalizedPosition = 1f;
        Refresh();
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
        SelectCurrentBread();
    }

    private void Select(int tid)
    {
        mSelectedTid = tid;
        Refresh();
    }

    private void Refresh()
    {
        if (mOven == null)
            return;

        var storage = GameInstance.Model.Storage;
        var ovens = GameInstance.Model.Oven.Ovens.ToList();
        mTextTitle.SetTextEx(Localize.Format("Card_OvenTitle", ovens.IndexOf(mOven) + 1));
        mBtnPrev.gameObject.SetActive(ovens.Count > 1);
        mBtnNext.gameObject.SetActive(ovens.Count > 1);
        mTextTray.SetTextEx(Localize.Format("Oven_Tray", mOven.TrayCount.Value, OvenModel.TrayLimit));
        mTextState.SetTextEx(mOven.IsBaking ? Localize.Format("Card_OvenBaking", storage.GetName(mOven.BakingTid), TextFormat.Seconds(mOven.SecondsLeft))
            : mOven.Bread != null ? Localize.Format("Oven_Current", storage.GetName(mOven.BreadTid.Value)) : Localize.Get("Card_OvenEmpty"));

        mRows.Show(mBreads, (row, bread) =>
        {
            bool isKnown = GameInstance.Model.RecipeBook.IsDiscovered(bread.Tid);
            row.Set(storage.GetName(bread.Tid), isKnown ? GetNeedText(bread) : Localize.Get("Oven_Unknown"), bread.Tid == mSelectedTid, !isKnown, () => Select(bread.Tid));
        });
        RefreshInfo(mBreads.First(b => b.Tid == mSelectedTid));
    }

    private void RefreshInfo(DessertRow bread)
    {
        var storage = GameInstance.Model.Storage;
        bool isKnown = GameInstance.Model.RecipeBook.IsDiscovered(bread.Tid);
        mIcon.Set(storage.GetIcon(bread.Tid), !isKnown);
        mTextName.SetTextEx(storage.GetName(bread.Tid));
        mTextPrice.SetTextEx(TextFormat.Gold(GameInstance.Model.Business.GetSalePrice(bread.Tid)));
        mTextDesc.SetTextEx(isKnown ? bread.Desc : Localize.Get("Oven_UnknownInfo"));

        int stock = storage.GetCount(bread.ProcessedTid);
        mRowNeed.Set(Localize.Get("Oven_Need"), GetNeedText(bread), UIColors.WHITE);
        mRowStock.Set(Localize.Get("Side_Storage"), Localize.Format("Common_Count", stock), stock < OvenModel.GetProcessedPerTray(bread) ? UIColors.ORANGE_LIGHT : UIColors.WHITE);
        mRowBake.Set(Localize.Get("Oven_Bake"), Localize.Format("Oven_BakeValue", mOven.BreadPerBake, TextFormat.Seconds(Balance.BakeTime)), UIColors.WHITE);

        if (isKnown)
            mBtnBake.Set(Localize.Get("Oven_BtnBake"), Bake, bread.Tid == mOven.BreadTid.Value ? Localize.Get("Oven_AlreadySet") : null);
        else
            mBtnBake.Set(Localize.Get("Oven_BtnRecipe"), () => LobbyNavigator.OpenShopItem(eZzikTab.Recipe, bread.Tid));
    }

    // "버터 2개" (트레이 한 칸에 드는 양)
    private static string GetNeedText(DessertRow bread) =>
        $"{GameInstance.Model.Storage.GetName(bread.ProcessedTid)} {Localize.Format("Common_Count", OvenModel.GetProcessedPerTray(bread))}";

    private void Bake()
    {
        bool isBaking = mOven.IsBaking;
        if (!GameInstance.Model.Oven.SetBread(mOven, mSelectedTid))
            return;
        GameInstance.Model.Alert.ShowToast(Localize.Format(isBaking ? "Oven_ToastNext" : "Oven_ToastSet", GameInstance.Model.Storage.GetName(mSelectedTid)));
        SelfClose();
        GameInstance.Sound.PlayUI(eUISound.Get);
    }
}
