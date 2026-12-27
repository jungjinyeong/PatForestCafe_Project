using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// "창고        999 / 999"처럼 왼쪽에 이름, 오른쪽에 값을 적는 한 줄. 누르면 이동하는 줄이면 값에 밑줄이 붙는다.
public class UIInfoRow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI mTextLabel;
    [SerializeField] private TextMeshProUGUI mTextValue;
    [Tooltip("누를 수 있는 줄에만 둔다.")]
    [SerializeField] private UIButtonEx mButton;

    private Action mOnClick;

    private void Awake()
    {
        if (mButton != null)
            mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);
    }

    public void Set(string label, string value, Action onClick = null) => Set(label, value, UIColors.TEXT, onClick);

    public void Set(string label, string value, Color valueColor, Action onClick = null)
    {
        mTextLabel.SetTextEx(label);
        mTextValue.SetTextEx(onClick != null ? $"<u>{value}</u>" : value);
        mTextValue.color = valueColor;
        mOnClick = onClick;
        if (mButton != null)
            mButton.interactable = onClick != null;
    }
}
