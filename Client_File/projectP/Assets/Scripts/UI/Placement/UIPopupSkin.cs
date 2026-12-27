using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 시설 커스텀(프리팹 UI_Popup_Skin). 테마를 고르면 미리 보기가 바뀌고, 버튼을 눌러야 산다·입힌다. 창을 닫으면 미리 보던 것은 취소된다.
public class UIPopupSkin : UIWndBase, IUIParam<UIPopupSkin.Param>
{
    public struct Param
    {
        public int PlacementId;
    }

    private const float REFRESH_SECONDS = 0.25f;

    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private UIPixelIcon mPreview;

    [Header("List")]
    [SerializeField] private ScrollRect mScroll;
    [SerializeField] private UIItemCell mCellTemplate;

    [Header("Bottom")]
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPrice;
    [SerializeField] private UIActionButton mBtnApply;

    private UITemplateList<UIItemCell> mCells;
    private List<FurnitureRow> mSkins = new List<FurnitureRow>();
    private int mPlacementId;
    private int mSelectedTid;

    public override eUIType GetUIType() => eUIType.PopupSkin;

    public override void Init()
    {
        base.Init();
        mCells = new UITemplateList<UIItemCell>(mCellTemplate);
        this.RepeatWhileActive(REFRESH_SECONDS, RefreshBottom);
    }

    public void Set(Param param) => mPlacementId = param.PlacementId;

    public override void Open()
    {
        base.Open();
        var record = GameInstance.Model.Placement.GetRecord(mPlacementId);
        var type = record != null ? PlacementModel.GetFurnitureType(record) : null;
        if (type == null)
        {
            SelfClose();
            return;
        }

        mSkins = SkinModel.GetSkins(type.Value);
        mSelectedTid = record.Tid;
        mTextTitle.SetTextEx(Localize.Format("Skin_Title", PlacementModel.GetFacilityTypeName(type.Value)));
        Refresh();
        // 지금 쓰는 테마가 보이는 줄까지 내린다.
        Canvas.ForceUpdateCanvases();
        int index = mSkins.FindIndex(s => s.Tid == mSelectedTid);
        mScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(index / Mathf.Max(1f, mSkins.Count - 1f));
    }

    protected override void OnLanguageChanged() => Refresh();

    private int CurrentTid => GameInstance.Model.Placement.GetRecord(mPlacementId)?.Tid ?? 0;

    private void Select(int tid)
    {
        mSelectedTid = tid;
        Refresh();
    }

    private void Refresh()
    {
        var placement = GameInstance.Model.Placement;
        mPreview.Set(placement.GetFurnitureIcon(mSelectedTid, false));
        mCells.Show(mSkins, (cell, skin) =>
        {
            string state = skin.Tid == CurrentTid ? Localize.Get("Skin_Using") : GameInstance.Model.Skin.IsOwned(skin.Tid) ? Localize.Get("Skin_Owned") : skin.Name;
            cell.Set(placement.GetFurnitureIcon(skin.Tid, false), state, () => Select(skin.Tid), skin.Tid == mSelectedTid);
        });
        RefreshBottom();
    }

    private void RefreshBottom()
    {
        var skin = mSkins.FirstOrDefault(s => s.Tid == mSelectedTid);
        if (skin == null)
            return;

        bool isUsing = skin.Tid == CurrentTid;
        bool isOwned = isUsing || GameInstance.Model.Skin.IsOwned(skin.Tid);
        bool isShort = !isOwned && GameInstance.Model.Item.Gold < skin.Price;
        mTextName.SetTextEx(skin.Name);
        mTextPrice.SetTextEx(isOwned ? Localize.Get("Skin_OwnedInfo") : TextFormat.Gold(skin.Price));
        mTextPrice.color = isShort ? UIColors.WARN : UIColors.MUTED;
        mBtnApply.Set(Localize.Get(isUsing ? "Skin_Using" : isOwned ? "Skin_BtnApply" : "Skin_BtnBuy"), Apply,
            isUsing ? string.Empty : isOwned ? null : FurnitureCard.GetLockReason(GameInstance.Model.Cafe.Stage.Value, skin.Price));
    }

    private void Apply()
    {
        if (!GameInstance.Model.Skin.TryApply(mPlacementId, mSelectedTid))
            return;
        GameInstance.Sound.PlayUI(eUISound.Get);
        Refresh();
    }
}
