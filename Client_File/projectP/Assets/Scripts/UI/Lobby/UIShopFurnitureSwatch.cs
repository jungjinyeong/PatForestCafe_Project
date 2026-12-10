using System;
using UnityEngine;
using UnityEngine.UI;
using UniRx;
using Extension;

// 상점가 [가구 구입] 상세의 색 선택 동그라미 하나(FurnitureVisualData 색상 목록 한 칸). 선택된 색은 체크 표시.
// 팝업이 템플릿을 복제해 쓰고, 복제할 때 Init()을 한 번 부른다.
public class UIShopFurnitureSwatch : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [Tooltip("스와치 색을 칠할 그림")]
    [SerializeField] private Image mColor;
    [Tooltip("선택 체크")]
    [SerializeField] private GameObject mCheck;

    private Action<int> mOnClick;

    public int ColorIndex { get; private set; }

    public void Init(Action<int> onClick)
    {
        mOnClick = onClick;
        mButton.OnSubscribeOnClick(() => mOnClick?.Invoke(ColorIndex)).AddTo(this);
    }

    public void Set(int colorIndex, Color color, bool isSelected)
    {
        ColorIndex = colorIndex;
        mColor.color = color;
        if (mCheck != null)
            mCheck.SetActive(isSelected);
    }
}
