using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 알림 패널의 한 줄. 급한 줄은 빨간 글씨, 재료 입고처럼 읽기만 하는 줄은 흐린 글씨다.
public class UIAlertRow : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mText;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(AlertData alert, Sprite icon, Action onClick)
    {
        mOnClick = onClick;
        mIcon.Set(icon);
        mText.SetTextEx(alert.Text);
        mText.color = alert.Level == eAlertLevel.High ? UIColors.WARN : alert.Level == eAlertLevel.Low ? UIColors.MUTED : UIColors.TEXT;
        mButton.interactable = alert.Type != eAlertType.StockIn;
    }
}
