using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 문자 화면 왼쪽의 칸 하나("1번 밀"과 진행 막대, 멈췄으면 까닭).
public class UIFarmSlotCell : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mIcon;
    [Tooltip("빈 칸에 보이는 더하기 그림.")]
    [SerializeField] private Sprite mEmptySprite;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UIGauge mGauge;
    [SerializeField] private TextMeshProUGUI mTextReason;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(FarmSlotData slot, bool isSelected, Action onClick)
    {
        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);

        var row = slot.Row;
        mIcon.Set(row != null ? GameInstance.Model.Storage.GetIcon(row.Tid) : mEmptySprite);
        mTextName.SetTextEx(Localize.Format("Chat_SlotName", slot.Index, row != null ? row.GrowerName : Localize.Get("Chat_SlotNone")));

        var state = slot.State.Value;
        bool isGrowing = state == eFarmSlotState.Growing;
        mGauge.gameObject.SetActive(isGrowing);
        mGauge.SetRatio(slot.Ratio);
        mTextReason.SetTextEx(isGrowing ? string.Empty : Localize.Get("Chat_Slot" + state));
    }
}
