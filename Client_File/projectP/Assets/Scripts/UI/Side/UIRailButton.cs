using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 오른쪽 아이콘 줄의 버튼 하나. 고른 메뉴는 흰 바탕과 왼쪽 화살표, 해결할 일은 빨간 숫자로 보인다.
public class UIRailButton : MonoBehaviour
{
    private const int BADGE_MAX = 9;

    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private GameObject mBadge;
    [SerializeField] private TextMeshProUGUI mTextBadge;

    public void Init(Action onClick) => mButton.OnSubscribeOnClick(onClick).AddTo(this);

    public void SetSelected(bool isSelected) => mSelectedMark.SetActive(isSelected);

    // count가 음수면 숫자 없이 점만 보인다(새 기록).
    public void SetBadge(int count)
    {
        mBadge.SetActive(count != 0);
        mTextBadge.SetTextEx(count > BADGE_MAX ? $"{BADGE_MAX}+" : count > 0 ? count.ToString() : string.Empty);
    }
}
