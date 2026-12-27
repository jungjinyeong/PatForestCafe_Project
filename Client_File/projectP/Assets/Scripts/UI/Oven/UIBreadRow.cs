using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 빵 고르기 창의 한 줄: 화살표, 빵 이름, 필요한 가공품.
public class UIBreadRow : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mCursor;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextNeed;
    [SerializeField] private Color mColorSelected = new Color32(0xFF, 0xF1, 0xD0, 0xFF);
    [SerializeField] private Color mColorNormal = new Color32(0xC9, 0xA7, 0x7C, 0xFF);
    [SerializeField] private Color mColorLocked = new Color32(0x7D, 0x62, 0x4C, 0xFF);

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(string breadName, string need, bool isSelected, bool isLocked, Action onClick)
    {
        mOnClick = onClick;
        mCursor.SetActive(isSelected);
        mTextName.SetTextEx(breadName);
        mTextNeed.SetTextEx(need);
        mTextName.color = isLocked ? mColorLocked : isSelected ? mColorSelected : mColorNormal;
        mTextNeed.color = isLocked ? mColorLocked : mColorNormal;
    }
}
