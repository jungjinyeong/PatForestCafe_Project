using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 직원을 보낼 곳 한 줄. 오른쪽에 "추천"이나 자리를 바꿀 직원 이름이 붙는다.
public class UIStaffPostRow : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextNote;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(string name, string note, bool isSelected, Action onClick)
    {
        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);
        mTextName.SetTextEx(name);
        mTextNote.SetTextEx(note);
    }
}
