using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 가공 시설 위에 늘어놓는 가공품 한 칸. 그림과 창고 수량, 모자란 원재료, 다음에 만들 것 표시.
public class UIKitchenProductTile : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mSelectedMark;
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [Tooltip("원재료가 모자랄 때 켜는 표시.")]
    [SerializeField] private GameObject mLackRoot;
    [SerializeField] private UIPixelIcon mLackIcon;
    [Tooltip("지금 것을 끝내고 만들 가공품에 켜는 표시.")]
    [SerializeField] private GameObject mNextMark;

    private Action mOnClick;

    private void Awake() => mButton.OnSubscribeOnClick(() => mOnClick?.Invoke()).AddTo(this);

    public void Set(KitchenFacilityData facility, CTable.ProcessRow process, Action onClick)
    {
        var storage = GameInstance.Model.Storage;
        int count = storage.GetCount(process.Tid);
        int lackTid = KitchenModel.GetLackRaw(process);
        bool isSelected = facility.ProductTid.Value == process.Tid;

        mOnClick = onClick;
        mSelectedMark.SetActive(isSelected);
        mIcon.Set(storage.GetIcon(process.Tid));
        mTextCount.SetTextEx(count.ToString());
        mTextCount.color = count > 0 ? UIColors.TEXT : UIColors.MUTED;
        mLackRoot.SetActive(lackTid != 0);
        if (lackTid != 0)
            mLackIcon.Set(storage.GetIcon(lackTid));
        mNextMark.SetActive(lackTid == 0 && isSelected && facility.IsWorking && facility.BatchTid != process.Tid);
    }
}
