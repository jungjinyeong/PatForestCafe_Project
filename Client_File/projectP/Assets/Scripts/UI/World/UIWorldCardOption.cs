using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 카드 안에서 고르는 한 줄(가공 시설의 [만들 것]).
public class UIWorldCardOption : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextDetail;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(WorldCardOption option, Action onClick)
    {
        mOnClick = onClick;
        mSelectedMark.SetActive(option.IsSelected);
        mIcon.Set(option.Icon);
        mTextName.SetTextEx(option.Name);
        mTextDetail.SetTextEx(option.Detail);
    }
}
