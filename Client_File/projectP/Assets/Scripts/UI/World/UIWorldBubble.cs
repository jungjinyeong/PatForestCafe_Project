using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 손님·직원 머리 위에 잠깐 뜨는 말풍선. 대상을 따라다닌다. 버튼이 있으면 커서를 올려 둔 동안 닫히지 않는다.
public class UIWorldBubble : MonoBehaviour
{
    // 그림 위 끝에서 말풍선 아래까지. 캐릭터 그림 위쪽은 비어 있어서, 그만큼 내려 꼬리가 머리에 닿게 한다.
    private const float HEAD_GAP = -7f;

    [SerializeField] private TextMeshProUGUI mText;
    [SerializeField] private UIActionButton mButton;

    private RectTransform mRect;
    private RectTransform mArea;
    private Camera mCamera;
    private IWorldTarget mTarget;
    private float mCloseTime;

    public bool IsOpen => gameObject.activeSelf;

    public void Init(RectTransform area, Camera worldCamera)
    {
        mArea = area;
        mCamera = worldCamera;
        mRect = (RectTransform)transform;
        Close();
    }

    public void Open(IWorldTarget target, string text)
    {
        mTarget = target;
        KeepOpen();
        gameObject.SetActive(true);
        mText.SetTextEx(text);
        SetButton(target.GetBubbleButton());
        LayoutRebuilder.ForceRebuildLayoutImmediate(mRect);
        LateUpdate();
    }

    public void Close()
    {
        mTarget = null;
        gameObject.SetActive(false);
    }

    private void KeepOpen() => mCloseTime = Time.unscaledTime + Balance.BubbleTime;

    private void SetButton(WorldCardButton button)
    {
        mButton.gameObject.SetActive(button != null);
        if (button != null)
            mButton.Set(button.Text, () => { Close(); button.OnClick(); });
    }

    private bool IsPointerOver => Pointer.current != null && RectTransformUtility.RectangleContainsScreenPoint(mRect, Pointer.current.position.ReadValue(), null);

    private void LateUpdate()
    {
        if (mButton.gameObject.activeSelf && IsPointerOver)
            KeepOpen();
        if (mTarget == null || mTarget.TargetTransform == null || !mTarget.TargetTransform.gameObject.activeInHierarchy || Time.unscaledTime >= mCloseTime)
        {
            Close();
            return;
        }

        var bounds = mTarget.TargetBounds;
        var head = new Vector3(bounds.center.x, bounds.max.y, 0f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(head), null, out var local);

        // 말풍선 왼쪽 아래 모서리의 자리. 게임 화면 밖으로 나가지 않게 한다.
        Vector2 size = mRect.rect.size;
        Rect area = mArea.rect;
        float x = Mathf.Clamp(local.x - size.x * 0.5f, area.xMin, area.xMax - size.x);
        float y = Mathf.Clamp(local.y + HEAD_GAP, area.yMin, area.yMax - size.y);
        mRect.localPosition = new Vector3(Mathf.Round(x + size.x * mRect.pivot.x), Mathf.Round(y + size.y * mRect.pivot.y), 0f);
    }
}
