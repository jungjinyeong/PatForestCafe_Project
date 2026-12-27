using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 물건 한 칸(창고, 상점, 책, 가진 가구, 재료 고르기). 칸마다 쓰지 않는 부품은 프리팹에서 비워 둔다.
public class UIItemCell : MonoBehaviour
{
    private const float DIM_ALPHA = 0.45f;

    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [Tooltip("수 글자의 바탕. 적을 수가 없으면 함께 숨긴다.")]
    [SerializeField] private GameObject mCountRoot;
    [Tooltip("그림 대신 크게 쓰는 글자(층 \"T2\").")]
    [SerializeField] private TextMeshProUGUI mTextIcon;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private GameObject mLockMark;
    [Tooltip("새 기록 표시(빨간 점).")]
    [SerializeField] private GameObject mNewMark;
    [Tooltip("창고에 없는 재료를 흐리게 보이는 데 쓴다.")]
    [SerializeField] private CanvasGroup mDimGroup;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(Sprite icon, string name, Action onClick, bool isSelected = false, bool isShadow = false)
    {
        mOnClick = onClick;
        mIcon.Set(icon, isShadow);
        mTextName.SetTextEx(name);
        SetSelected(isSelected);
        SetCount(string.Empty);
        SetLocked(false);
        SetNew(false);
        SetDim(false);
        mButton.interactable = onClick != null;
    }

    public void SetSelected(bool isSelected) => mSelectedMark.SetActiveEx(isSelected);

    public void SetIconText(string text) => mTextIcon.SetTextEx(text);

    public void SetCount(string count) => SetCount(count, UIColors.WHITE);

    public void SetCount(string count, Color color)
    {
        if (mTextCount == null)
            return;
        mCountRoot.SetActiveEx(!string.IsNullOrEmpty(count));
        mTextCount.text = count;
        mTextCount.color = color;
    }

    public void SetLocked(bool isLocked) => mLockMark.SetActiveEx(isLocked);
    public void SetNew(bool isNew) => mNewMark.SetActiveEx(isNew);

    public void SetDim(bool isDim)
    {
        if (mDimGroup != null)
            mDimGroup.alpha = isDim ? DIM_ALPHA : 1f;
    }
}
