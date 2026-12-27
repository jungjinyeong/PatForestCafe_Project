using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 태블릿의 똘이 문자. 칸과 심을 것을 고르면 문장이 완성되고, [보내기]를 누르면 바로 심는다. 비용은 없다.
public class UITabletChatPage : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;

    [Header("Slot")]
    [Tooltip("밭 / 목장.")]
    [SerializeField] private UITabBar mTabs;
    [SerializeField] private UIFarmSlotCell mSlotTemplate;

    [Header("Chat")]
    [SerializeField] private ScrollRect mChatScroll;
    [SerializeField] private UIChatBubble mBubbleTemplate;

    [Header("Seed")]
    [SerializeField] private ScrollRect mSeedScroll;
    [SerializeField] private UIItemCell mSeedTemplate;
    [SerializeField] private TextMeshProUGUI mTextSentence;
    [SerializeField] private UIActionButton mBtnSend;

    private UITemplateList<UIFarmSlotCell> mSlotCells;
    private UITemplateList<UIChatBubble> mBubbles;
    private UITemplateList<UIItemCell> mSeedCells;
    private FarmSlotData mSlot;
    private IngredientRow mSeed;

    private static readonly eIngredientPlace[] PLACES = { eIngredientPlace.Farm, eIngredientPlace.Ranch };
    private eIngredientPlace Place => PLACES[mTabs.Selected];

    public void Init()
    {
        mSlotCells = new UITemplateList<UIFarmSlotCell>(mSlotTemplate);
        mBubbles = new UITemplateList<UIChatBubble>(mBubbleTemplate);
        mSeedCells = new UITemplateList<UIItemCell>(mSeedTemplate);
        mTabs.Init(_ => SelectSlot(GetDefaultSlot(), null));
        GameInstance.Model.Chat.Changed.Where(_ => isActiveAndEnabled).Subscribe(_ => RefreshChat()).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, RefreshSlots);
    }

    // slot이 없으면 마지막에 보던 탭의 빈 칸을, seedTid가 0이면 지금 자라는 것을 골라 둔다.
    public void Open(FarmSlotData slot, int seedTid)
    {
        for (int i = 0; i < PLACES.Length; i++)
            mTabs.SetText(i, FarmModel.GetPlaceName(PLACES[i]));
        if (slot != null)
            mTabs.Mark(System.Array.IndexOf(PLACES, slot.Place));
        SelectSlot(slot ?? GetDefaultSlot(), GameInstance.Table.Get<IngredientRow>(seedTid));
        RefreshChat();
    }

    private FarmSlotData GetDefaultSlot()
    {
        var slots = GetSlots();
        return slots.FirstOrDefault(s => s.ItemTid.Value == 0) ?? slots.FirstOrDefault();
    }

    private List<FarmSlotData> GetSlots() => GameInstance.Model.Farm.GetSlots(Place).Where(s => s.IsUnlocked.Value).ToList();

    private void SelectSlot(FarmSlotData slot, IngredientRow seed)
    {
        mSlot = slot;
        mSeed = seed ?? slot?.Row ?? FarmModel.GetSeedRows(Place).FirstOrDefault(s => GameInstance.Model.Farm.IsSeedUnlocked(s.Tid));
        RefreshSlots();
        RefreshSeeds();
    }

    private void RefreshSlots() => mSlotCells.Show(GetSlots(), (cell, slot) => cell.Set(slot, slot == mSlot, () => SelectSlot(slot, null)));

    private void RefreshSeeds()
    {
        var farm = GameInstance.Model.Farm;
        mSeedCells.Show(FarmModel.GetSeedRows(Place), (cell, row) =>
        {
            bool isUnlocked = farm.IsSeedUnlocked(row.Tid);
            cell.Set(GameInstance.Model.Storage.GetIcon(row.Tid), null, () => OnClickSeed(row, isUnlocked), row == mSeed, !isUnlocked);
            cell.SetLocked(!isUnlocked);
        });
        mTextSentence.SetTextEx(ChatModel.GetRequestText(mSlot, mSeed));
        mBtnSend.Set(Localize.Get("Chat_BtnSend"), OnClickSend, mSlot != null && mSeed != null ? null : string.Empty);
    }

    // 아직 없는 씨앗은 찍찍이의 그 상품으로 보낸다.
    private void OnClickSeed(IngredientRow row, bool isUnlocked)
    {
        if (!isUnlocked)
        {
            LobbyNavigator.OpenShopItem(eZzikTab.Farm, row.Tid);
            return;
        }
        mSeed = row;
        RefreshSeeds();
    }

    private void OnClickSend()
    {
        bool isReplacing = mSlot.ItemTid.Value != 0 && mSlot.ItemTid.Value != mSeed.Tid;
        if (isReplacing)
            LobbyNavigator.Confirm(Localize.Get("Chat_ReplaceConfirm"), Send);
        else
            Send();
    }

    private void Send()
    {
        if (GameInstance.Model.Chat.Send(mSlot, mSeed))
            GameInstance.Sound.PlayUI(eUISound.Get);
        RefreshSlots();
    }

    private void RefreshChat()
    {
        mBubbles.Show(GameInstance.Model.Chat.Log, (bubble, message) => bubble.Set(message));
        // 새 말풍선의 높이가 정해진 뒤 맨 아래로 내린다.
        LayoutRebuilder.ForceRebuildLayoutImmediate(mChatScroll.content);
        mChatScroll.verticalNormalizedPosition = 0f;
    }
}
