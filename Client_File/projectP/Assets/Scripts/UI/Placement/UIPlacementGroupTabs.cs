using System;
using UniRx;
using UnityEngine;
using Extension;

// 배치 화면 아래 트레이의 상위 탭(바닥가구/벽가구/바닥 타일/벽 타일). 탭 순서 = CTable.eFurniturePlaceGroup 값 순서.
// 하위 카테고리 탭은 UIFurnitureCategoryTabs를 그대로 쓴다.
public class UIPlacementGroupTabs : MonoBehaviour
{
    [SerializeField] private UIButtonEx[] mTabButtons;
    [SerializeField] private GameObject[] mTabSelectedMarks;

    private Action<CTable.eFurniturePlaceGroup> mOnSelect;

    public CTable.eFurniturePlaceGroup Selected { get; private set; } = CTable.eFurniturePlaceGroup.FloorFurniture;

    public void Init(Action<CTable.eFurniturePlaceGroup> onSelect)
    {
        mOnSelect = onSelect;

        for (int i = 0; i < mTabButtons.Length; i++)
        {
            var group = (CTable.eFurniturePlaceGroup)i;
            mTabButtons[i].OnSubscribeOnClick(() => Select(group)).AddTo(this);
        }
    }

    public void Select(CTable.eFurniturePlaceGroup group)
    {
        Selected = group;
        for (int i = 0; i < mTabSelectedMarks.Length; i++)
        {
            if (mTabSelectedMarks[i] != null)
                mTabSelectedMarks[i].SetActive(i == (int)group);
        }
        mOnSelect?.Invoke(group);
    }
}
