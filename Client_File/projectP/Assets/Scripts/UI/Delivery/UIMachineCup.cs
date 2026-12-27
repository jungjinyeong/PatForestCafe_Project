using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 픽업대의 한 칸. 누르면 고르고, 주문서 위로 끌어다 놓으면 바로 보낸다.
public class UIMachineCup : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private UIPixelIcon mIcon;
    [SerializeField] private GameObject mFilledRoot;
    [Tooltip("보낼 컵으로 고른 노란 테두리.")]
    [SerializeField] private GameObject mSelectedMark;

    private Action mOnClick;
    private Action<Vector2> mOnDrag;
    private Action<Vector2> mOnDrop;

    public DeliveryCupData Cup { get; private set; }

    // onDrop: 놓은 화면 위치.
    public void Init(Action onClick, Action<Vector2> onDrag, Action<Vector2> onDrop)
    {
        mOnClick = onClick;
        mOnDrag = onDrag;
        mOnDrop = onDrop;
    }

    public void Set(DeliveryCupData cup, bool isSelected)
    {
        Cup = cup;
        mFilledRoot.SetActive(cup != null);
        mIcon.Set(cup != null ? GameInstance.Model.Drink.GetIcon(cup.ResultTid) : null);
        mSelectedMark.SetActive(cup != null && isSelected);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Cup != null && !eventData.dragging)
            mOnClick();
    }

    public void OnBeginDrag(PointerEventData eventData) => Drag(eventData);
    public void OnDrag(PointerEventData eventData) => Drag(eventData);

    public void OnEndDrag(PointerEventData eventData)
    {
        if (Cup != null)
            mOnDrop(eventData.position);
    }

    private void Drag(PointerEventData eventData)
    {
        if (Cup != null)
            mOnDrag(eventData.position);
    }
}
