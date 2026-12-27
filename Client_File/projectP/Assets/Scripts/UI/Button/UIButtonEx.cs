using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 공용 버튼. 누르는 동안 1칸 내려가고, 누르면 톡 소리가 난다.
public class UIButtonEx : Button
{
    private const float PRESS_OFFSET = 1f;

    private bool mIsLowered;
    // 내려간 자리. 누르는 사이 레이아웃이 자리를 다시 잡았으면 되돌리지 않는다.
    private Vector2 mLoweredPosition;

    // 창 바깥처럼 화면을 덮는 버튼은 움직이지 않는다.
    private bool IsFullScreen
    {
        get
        {
            var rect = (RectTransform)transform;
            return rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one;
        }
    }

    protected override void OnDisable()
    {
        Restore();
        base.OnDisable();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        onClick.RemoveAllListeners();
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left && IsInteractable() && !IsFullScreen)
            Lower();
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        Restore();
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && IsInteractable() && GameInstance.Sound != null)
            GameInstance.Sound.PlayUI(eUISound.Tap);
        base.OnPointerClick(eventData);
    }

    private void Lower()
    {
        if (mIsLowered)
            return;

        mIsLowered = true;
        var rect = (RectTransform)transform;
        rect.anchoredPosition += Vector2.down * PRESS_OFFSET;
        mLoweredPosition = rect.anchoredPosition;
        SetTopPadding(-PRESS_OFFSET);
    }

    private void Restore()
    {
        if (!mIsLowered)
            return;

        mIsLowered = false;
        var rect = (RectTransform)transform;
        if (rect.anchoredPosition == mLoweredPosition)
            rect.anchoredPosition += Vector2.up * PRESS_OFFSET;
        SetTopPadding(0f);
    }

    // 맨 위 끝을 눌렀을 때 버튼이 내려가며 커서가 밖으로 나가지 않도록, 그만큼 누르는 영역을 위로 늘린다.
    private void SetTopPadding(float padding)
    {
        if (targetGraphic == null)
            return;

        var padded = targetGraphic.raycastPadding;
        padded.w = padding;
        targetGraphic.raycastPadding = padded;
    }
}
