using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 층 이동 패널의 층 한 줄. 지금 층은 진한 갈색, 잠긴 층은 흐린 색과 자물쇠.
public class UIFloorRow : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mBgCurrent;
    [SerializeField] private GameObject mBgOpen;
    [SerializeField] private GameObject mBgLocked;
    [SerializeField] private GameObject mLockMark;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextDesc;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(CTable.FloorRow row, bool isCurrent, bool isLocked, Action onClick)
    {
        mOnClick = onClick;
        mBgCurrent.SetActive(isCurrent);
        mBgOpen.SetActive(!isCurrent && !isLocked);
        mBgLocked.SetActive(!isCurrent && isLocked);
        mLockMark.SetActive(isLocked);
        mTextName.SetTextEx(row.Name);
        mTextDesc.SetTextEx(row.Desc);

        var color = isCurrent ? UIColors.WHITE : isLocked ? UIColors.MUTED : UIColors.TEXT;
        mTextName.color = color;
        mTextDesc.color = color;
    }
}
