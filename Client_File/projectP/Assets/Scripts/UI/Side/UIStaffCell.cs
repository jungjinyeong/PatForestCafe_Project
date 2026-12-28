using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 직원 패널의 직원 한 명. 얼굴, 이름과 레벨, 맡은 곳이나 쉬는 까닭.
public class UIStaffCell : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mPortrait;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPost;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(StaffData staff, bool isSelected, Action onClick)
    {
        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);
        mPortrait.Set(staff.Portrait);
        SetTexts(staff, mTextName, mTextPost);
    }

    // 이름과 레벨, 맡은 곳이나 쉬는 까닭. 말풍선(UIStaffBubble)의 머리글도 같은 글을 쓴다.
    public static void SetTexts(StaffData staff, TextMeshProUGUI textName, TextMeshProUGUI textPost)
    {
        string name = Localize.Format("Staff_NameLevel", staff.Name, staff.Level.Value);
        textName.SetTextEx(staff.PendingPost.Value.HasValue ? Localize.Format("Staff_NamePending", name) : name);

        string reason = StaffModel.GetStopReason(staff.Post.Value);
        bool isResting = staff.Post.Value == eStaffPost.Rest;
        textPost.SetTextEx(isResting ? Localize.Get("Staff_RestNoWage") : reason ?? StaffModel.GetPostName(staff.Post.Value));
        textPost.color = reason != null ? UIColors.WARN : UIColors.MUTED;
    }
}
