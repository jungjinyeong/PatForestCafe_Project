using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 상점가 [가구 구입](UIPopupShopFurniture) 왼쪽 그리드의 가구 카드 한 칸 — 그림·이름·코인+가격(이미 산 바닥타일·벽지는 "보유").
// 선택된 카드는 초록 테두리(mSelectedMark). 팝업이 템플릿을 복제해 쓰고, 복제할 때 Init()을 한 번 부른다.
public class UIShopFurnitureCard : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private Image mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPrice;
    [Tooltip("가격 앞 코인 그림. 이미 산 바닥타일·벽지(보유)면 숨긴다.")]
    [SerializeField] private GameObject mCoin;
    [Tooltip("선택 표시(초록 배경·테두리)")]
    [SerializeField] private GameObject mSelectedMark;

    private Action<UIShopFurnitureCard> mOnClick;

    public UIScrollFurnitureData Data { get; private set; }

    public void Init(Action<UIShopFurnitureCard> onClick)
    {
        mOnClick = onClick;
        mButton.OnSubscribeOnClick(() => mOnClick?.Invoke(this)).AddTo(this);
    }

    public void Set(UIScrollFurnitureData data, bool isSelected)
    {
        Data = data;

        var icon = GameInstance.Model.Placement.GetFurnitureIcon(data.Tid, data.IsSub);
        mIcon.sprite = icon;
        mIcon.preserveAspect = true;
        mIcon.enabled = icon != null;

        mTextName.SetTextEx(data.Name);
        if (mCoin != null)
            mCoin.SetActive(!data.IsUnlimitedUnlocked);
        mTextPrice.SetTextEx(data.IsUnlimitedUnlocked ? Localize.Get("Placement_Owned") : $"{data.Price:N0} G");

        SetSelected(isSelected);
    }

    public void SetSelected(bool isSelected)
    {
        if (mSelectedMark != null)
            mSelectedMark.SetActive(isSelected);
    }
}
