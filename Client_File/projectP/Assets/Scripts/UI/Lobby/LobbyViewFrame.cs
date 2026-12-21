using UnityEngine;
using UnityEngine.UI;

// 로비 월드를 둘러싸는 액자(UI_Root_Lobby/ViewFrame). 카메라는 화면 전체를 그리고, 액자 UI가 가장자리를 덮는다.
// 안쪽 영역(mInner)의 화면상 중심을 알려 주면 LobbyFloorCameraController가 월드 중심을 그 자리에 맞춘다.
// 액자 테두리는 raycastTarget이 켜져 있어 테두리 위 클릭은 월드(가구 배치)로 가지 않는다.
// 2026-12: 보이는 액자는 층마다 붙는 월드 액자(LobbyWorldFrame)로 옮겼다. 이 UI 액자는 테두리 그림(mInner의 부모 Frame Image)을 끄고
// 안쪽 영역(카메라 가운데 맞추기·이동 범위 기준)과 오른쪽 SideBg만 쓴다.
public class LobbyViewFrame : MonoBehaviour
{
    [Tooltip("액자 안쪽(월드가 보이는 영역). 테두리 안쪽 가장자리에 맞춘 투명 RectTransform.")]
    [SerializeField] private RectTransform mInner;
    [Tooltip("화면 고정 테두리 그림을 보일지. 층별 월드 액자(LobbyWorldFrame)를 쓰면 끈다.")]
    [SerializeField] private bool mShowScreenBorder = false;

    private readonly Vector3[] mCorners = new Vector3[4];
    private Canvas mRootCanvas;

    private void Awake()
    {
        CacheCanvas();

        var border = mInner != null && mInner.parent != null ? mInner.parent.GetComponent<Image>() : null;
        if (border != null)
            border.enabled = mShowScreenBorder;
    }

    // 액자 안쪽 중심의 Viewport 좌표(0~1). 액자가 꺼져 있거나 화면 크기가 0이면 false.
    public bool TryGetInnerViewportCenter(out Vector2 viewportCenter)
    {
        bool ok = TryGetInnerViewportRect(out var rect);
        viewportCenter = ok ? rect.center : new Vector2(0.5f, 0.5f);
        return ok;
    }

    // 액자 안쪽 영역의 Viewport 사각형(0~1). 카메라 좌우 이동 범위(보이는 폭)를 재는 데도 쓴다.
    public bool TryGetInnerViewportRect(out Rect viewportRect)
    {
        return TryGetViewportRect(mInner, out viewportRect);
    }

    // 액자와 같은 캔버스에 있는 UI(배치 트레이 등)의 Viewport 사각형(0~1). 꺼져 있으면 false.
    public bool TryGetViewportRect(RectTransform target, out Rect viewportRect)
    {
        viewportRect = new Rect(0f, 0f, 1f, 1f);
        if (target == null || !target.gameObject.activeInHierarchy || Screen.width <= 0 || Screen.height <= 0)
            return false;

        // 캔버스 렌더 모드(Overlay / Screen Space - Camera)에 상관없이 화면 픽셀 좌표로 바꾼다.
        // 매 프레임 불리므로 캔버스는 처음 한 번만 찾는다(UIManager가 캔버스 아래로 옮긴 뒤 Awake가 불린다).
        if (mRootCanvas == null)
            CacheCanvas();
        if (mRootCanvas == null)
            return false;
        var uiCamera = mRootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mRootCanvas.worldCamera;

        target.GetWorldCorners(mCorners);
        var min = RectTransformUtility.WorldToScreenPoint(uiCamera, mCorners[0]);
        var max = RectTransformUtility.WorldToScreenPoint(uiCamera, mCorners[2]);
        viewportRect = Rect.MinMaxRect(min.x / Screen.width, min.y / Screen.height, max.x / Screen.width, max.y / Screen.height);
        return true;
    }

    private void CacheCanvas()
    {
        var canvas = mInner != null ? mInner.GetComponentInParent<Canvas>() : null;
        mRootCanvas = canvas != null ? canvas.rootCanvas : null;
    }
}
