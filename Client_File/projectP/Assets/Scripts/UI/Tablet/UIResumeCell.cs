using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 냥력사무소 왼쪽의 이력서 한 장(얼굴, 이름, 희망하는 일).
public class UIResumeCell : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mPortrait;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextWish;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(ResumeData resume, bool isSelected, Action onClick)
    {
        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);
        mPortrait.Set(StaffData.GetPortrait(resume.Row));
        mTextName.SetTextEx(resume.Row.Name);
        mTextWish.SetTextEx(Localize.Format("Hire_WishShort", Localize.Get("Hire_Job" + resume.Row.WishJob)));
    }
}
