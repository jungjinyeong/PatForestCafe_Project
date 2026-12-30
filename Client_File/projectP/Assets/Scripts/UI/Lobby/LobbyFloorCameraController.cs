using System;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering.Universal;
using TMPro;
using Extension;

// 로비 카메라(카페 층, 조리실, 밭, 목장, 마을). 보고 있는 층 종류에 따라 카메라 배경색을 바꾼다. 층 이동(MoveToFloor — LobbyNavigator.GoFloor가 부른다), 마우스 휠 줌,
// A/D·←/→ 좌우 이동, ↑/↓ 위아래 이동(W/S는 층 이동 단축키), 마우스 드래그 이동(가운데 버튼은 항상, 왼쪽 버튼은 배치 모드에서는 빈 곳만)을 담당한다. 이동은 그 층 배치 영역(WaypointGroup.ZoneAreas) 끝까지만 되고, 층을 바꾸면 가운데로 돌아간다.
// 밭과 목장은 그림 한 장(738×540)이 게임 화면을 꽉 채우는 배율로 고정하고 줌과 이동을 하지 않는다.
// 마을은 그림 한 장(1920×540)의 높이를 화면에 맞추고 옆으로만 움직인다. 처음에는 우리 카페가 보인다.
// 액자(LobbyViewFrame)가 있으면 월드 중심이 액자 안쪽 가운데에 보이도록 카메라를 옮긴다(줌/해상도가 바뀌어도 매 프레임 맞춘다).
// 층 이동 목표 Y좌표는 GameInstance.WayPoint에 등록된 WaypointGroup(Order=층 ID, Floor.csv Tid)의 위치를 그대로 사용한다.
// MoveToFloor 자체는 잠긴 층도 막지 않는다. 잠긴 층인지는 LobbyNavigator.GoFloor가 본다.
// 팝업이 떠 있거나 포인터가 UI 위에 있으면 줌하지 않는다.
public class LobbyFloorCameraController : MonoBehaviour
{
    // 밭·목장 그림의 세로 크기(월드 단위, 540픽셀 ÷ PPU 32, 마을 그림과 같은 도트 크기). 이만큼이 화면 높이가 된다.
    private const float PICTURE_HEIGHT = 540f / 32f;

    [SerializeField] private Camera mCamera;
    // 층 종류별 카메라 배경색(층 바깥·층 사이 빈 공간). 테라스는 야외 느낌이 나도록 하늘색.
    [SerializeField] private Color mStoreBgColor = new Color(0.24f, 0.15f, 0.09f, 0f);
    [SerializeField] private Color mTerraceSkyColor = new Color(0.55f, 0.78f, 0.93f, 0f);
    [SerializeField] private Color mKitchenBgColor = new Color(0.13f, 0.12f, 0.13f, 0f);
    [SerializeField] private Color mFarmBgColor = new Color32(0x6F, 0x9A, 0x4A, 0);
    [SerializeField] private Color mRanchBgColor = new Color32(0x7F, 0xA8, 0x50, 0);
    [SerializeField] private Color mVillageBgColor = new Color32(0x4E, 0x7A, 0x45, 0);
    [SerializeField] private float mScrollThrottleSeconds = 0.2f; // 휠 한 번(노치)당 줌 한 단계만 바뀌도록 하는 디바운스 간격

    [Header("Zoom")]
    // PixelPerfectCamera(crop 없음)는 화면을 "에셋 1픽셀 = 화면 N픽셀"의 정수 배율로만 확대하므로, 줌도 이 배율(pixel ratio)을
    // 한 단계씩 바꾼다(1080p 기준 1=0.5배, 2=기본, 3=1.5배, 4=2배). 기준 해상도만 바꾸고 에셋 PPU는 그대로라 픽셀 퍼펙트가 유지된다.
    // 기본 화면은 2. 최소 1 = 휠로 한 단계 더 멀리(시야 2배) 볼 수 있다 — 이때는 로비 월드 바깥 빈 공간과 위·아래층이 같이 보인다.
    [SerializeField] private int mMinPixelRatio = 1;
    [SerializeField] private int mMaxPixelRatio = 4;
    // PixelPerfectCamera가 없을 때의 대체 줌(orthographicSize 배율) 범위와 한 단계 비율.
    [SerializeField] private float mFallbackMinZoom = 0.5f;
    [SerializeField] private float mFallbackMaxZoom = 2f;
    [SerializeField] private float mFallbackZoomStep = 1.25f;

    [Header("Pan (A/D · ←/→, ↑/↓)")]
    [Tooltip("초당 이동량(보이는 화면 폭 배수). 줌을 당길수록 같은 키 입력에 덜 움직인다.")]
    [SerializeField] private float mPanSpeed = 0.6f;
    [Tooltip("배치 영역 바깥으로 더 볼 수 있는 상하좌우 여유(월드 단위). 벽 외곽선이 배치 영역보다 1칸 바깥에 있어 1 이상이어야 상단 바에 가리지 않는다.")]
    [SerializeField] private float mPanMargin = 1f;
    [Tooltip("마우스 드래그 이동을 시작하는 최소 거리(화면 픽셀). 이보다 덜 움직이면 클릭으로 본다.")]
    [SerializeField] private float mDragThresholdPixels = 8f;

    private PixelPerfectCamera mPixelPerfect;
    private bool mIsCameraCached;
    private float mBaseOrthographicSize;
    private int mPixelRatio;          // 0 = 아직 줌하지 않음(첫 휠 입력 때 현재 배율에서 시작)
    private float mFallbackZoom = 1f;
    // 밭·목장·마을을 보는 동안 켜진다.
    private bool mIsPictureFloor;
    // 마을을 보고 있으면 그 마을. 아니면 null.
    private VillagePlaceView mVillage;

    // 카메라 기준 위치: x = 씬에 놓인 카메라 x(밭·목장·마을은 그림 가운데인 층 x), y = 보고 있는 층(WaypointGroup) y. 실제 위치 = 기준 + 이동 + 액자 보정.
    private float mSceneX;
    private float mBaseX;
    private float mFloorY;
    private float mPanX;
    private float mPanY;

    // 마우스 드래그 이동. 누른 버튼을 놓을 때까지 그 버튼만 본다.
    private ButtonControl mDragButton;
    private Vector2 mDragLastPos;
    private Vector2 mDragPressPos;
    private bool mIsDragging;

    // 보고 있는 층의 배치 영역 끝(월드 좌표). 영역이 없으면 이동을 막는다.
    private bool mHasFloorBounds;
    private float mFloorMinX;
    private float mFloorMaxX;
    private float mFloorMinY;
    private float mFloorMaxY;

    // 로비 액자(UI_Root_Lobby/ViewFrame). UIRootLobby가 Init 전에 넘겨준다. 없으면 화면 가운데를 기준으로 한다.
    private LobbyViewFrame mViewFrame;

    public Camera WorldCamera => mCamera;

    private void Awake()
    {
        CacheSceneCamera();
    }

    public void SetViewFrame(LobbyViewFrame viewFrame)
    {
        mViewFrame = viewFrame;
    }

    public void Init()
    {
        CacheSceneCamera();
        SubscribeZoomInput();

        Observable.EveryUpdate()
            .Subscribe(_ =>
            {
                TickPan();
                TickDragPan();
            })
            .AddTo(this);

        // PixelPerfectCamera가 렌더 직전에 orthographicSize를 정하므로, 보정은 매 프레임 끝에 다시 계산한다(값이 같으면 위치를 건드리지 않는다).
        Observable.EveryLateUpdate()
            .Subscribe(_ => ApplyCameraPosition())
            .AddTo(this);

        // 이어서 할 때는 마지막으로 보던 곳에서 시작한다.
        var floor = GameInstance.Model.Floor;
        var startFloor = FindGroupByFloor(floor.ViewingFloor.Value);
        if (startFloor == null)
            startFloor = FindGroupByFloor(floor.DefaultViewFloor);
        if (startFloor != null)
            SnapToFloor(startFloor);
    }

    public void MoveToFloor(int floor)
    {
        if (!GameInstance.Model.Floor.Exists(floor)) return;

        var group = FindGroupByFloor(floor);
        if (group == null) return;

        // 전환 연출(UI_Transition)로 화면을 덮고, 가려진 동안 카메라 좌표만 즉시 옮긴 뒤 걷어낸다.
        // 연출이 없으면 예전 검은 화면(UI_Indicator), 그것도 없으면 바로 옮긴다.
        var ui = GameInstance.UI;
        if (ui != null && ui.Transition != null)
            ui.Transition.Play(() => SnapToFloor(group));
        else if (ui != null && ui.Indicator != null)
            ui.Indicator.Play(() => SnapToFloor(group));
        else
            SnapToFloor(group);
    }

    // 그 자리가 게임 화면 밖이면 가운데에 보이도록 옮긴다. 층 끝을 넘지 않게 하는 것은 ApplyCameraPosition이 맡는다.
    public void EnsureVisible(Bounds bounds)
    {
        if (mCamera == null || !mHasFloorBounds || mViewFrame == null || !mViewFrame.TryGetInnerViewportRect(out var inner))
            return;

        Vector2 min = mCamera.WorldToViewportPoint(bounds.min);
        Vector2 max = mCamera.WorldToViewportPoint(bounds.max);
        if (inner.Contains(min) && inner.Contains(max))
            return;

        mPanX = bounds.center.x - mBaseX;
        mPanY = bounds.center.y - mFloorY;
        ApplyCameraPosition();
    }

    // 씬에 놓인 카메라의 처음 값을 한 번만 잰다. 로비 화면이 꺼진 채로 Init이 먼저 불리고 Awake는 화면을 열 때 불리므로,
    // Awake가 이미 옮긴 카메라 위치를 기준으로 다시 잡으면 처음 화면이 어긋난다.
    private void CacheSceneCamera()
    {
        if (mIsCameraCached)
            return;
        if (mCamera == null)
            mCamera = Camera.main;
        if (mCamera == null)
            return;

        mIsCameraCached = true;
        mPixelPerfect = mCamera.GetComponent<PixelPerfectCamera>();
        mBaseOrthographicSize = mCamera.orthographicSize;
        mSceneX = mCamera.transform.position.x;
        mBaseX = mSceneX;
        mFloorY = mCamera.transform.position.y;
    }

    private void SubscribeZoomInput()
    {
        Observable.EveryUpdate()
            .Where(_ => Mouse.current != null)
            .Select(_ => Mouse.current.scroll.ReadValue().y)
            .Where(delta => Mathf.Abs(delta) > 0.01f)
            .Where(_ => CanZoom())
            .ThrottleFirst(TimeSpan.FromSeconds(mScrollThrottleSeconds))
            .Subscribe(delta => Zoom(delta > 0f ? 1 : -1))
            .AddTo(this);
    }

    // 팝업이 떠 있으면(팝업 안 스크롤 목록 등) 줌을 무시한다. 포인터가 UI 위(오른쪽 패널, 상단 바 등)일 때도 무시.
    // 가구를 들고 있는 동안 떠 있는 확정/취소 팝업은 예외(들고 있는 채로 줌·이동해 가려진 곳에 놓을 수 있게).
    private bool CanZoom()
    {
        if (mCamera == null || !mCamera.enabled || mIsPictureFloor)
            return false;

        if (HasBlockingPopup())
            return false;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return false;

        return true;
    }

    // A/D·←/→, ↑/↓를 누르고 있는 동안 움직인다. 범위 제한은 ApplyCameraPosition에서 한다(줌으로 보이는 영역이 바뀌어도 맞도록).
    private void TickPan()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || mCamera == null)
            return;

        var dir = Vector2.zero;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) dir.x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) dir.x += 1f;
        if (keyboard.downArrowKey.isPressed) dir.y -= 1f;
        if (keyboard.upArrowKey.isPressed) dir.y += 1f;
        if (dir == Vector2.zero || !CanPan())
            return;

        // 위아래도 같은 속도(보이는 화면 폭 기준). 영업 준비 중 등 게임 시간이 멈춰 있어도 움직이도록 unscaled.
        float speed = mPanSpeed * mCamera.orthographicSize * 2f * mCamera.aspect * Time.unscaledDeltaTime;
        mPanX += dir.x * speed;
        mPanY += dir.y * speed;
    }

    // 마우스로 화면을 잡아 끌면 그만큼 반대로 카메라가 움직인다(잡은 바닥이 커서를 따라온다).
    // 가운데 버튼은 언제나, 왼쪽 버튼은 배치 모드에서 가구를 옮기거나 놓는 데 쓰지 않을 때만(CanDragPanWithLeft).
    // UI 위에서 누른 경우는 시작하지 않는다. 임계 거리 전까지는 움직이지 않아 손님 클릭 등과 섞이지 않는다.
    private void TickDragPan()
    {
        var mouse = Mouse.current;
        if (mouse == null || mCamera == null)
            return;

        if (mDragButton == null)
        {
            ButtonControl pressed = null;
            if (mouse.middleButton.wasPressedThisFrame)
                pressed = mouse.middleButton;
            else if (mouse.leftButton.wasPressedThisFrame && CanDragPanWithLeft(mouse.position.ReadValue()))
                pressed = mouse.leftButton;

            if (pressed == null || !mCamera.enabled || !CanPan())
                return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            mDragButton = pressed;
            mDragPressPos = mouse.position.ReadValue();
            mDragLastPos = mDragPressPos;
            mIsDragging = false;
            return;
        }

        if (!mDragButton.isPressed || !CanPan())
        {
            mDragButton = null;
            mIsDragging = false;
            return;
        }

        var pos = mouse.position.ReadValue();
        if (!mIsDragging)
        {
            if ((pos - mDragPressPos).sqrMagnitude < mDragThresholdPixels * mDragThresholdPixels)
                return;
            mIsDragging = true;
        }

        var delta = pos - mDragLastPos;
        mDragLastPos = pos;
        if (delta == Vector2.zero || !mCamera.orthographic || Screen.height <= 0)
            return;

        // 화면 1픽셀 = 월드 (세로 보이는 높이 / 화면 높이).
        float worldPerPixel = mCamera.orthographicSize * 2f / Screen.height;
        mPanX -= delta.x * worldPerPixel;
        mPanY -= delta.y * worldPerPixel;
    }

    // 배치 모드의 왼쪽 버튼은 들고 있는 가구를 놓거나, 철거하거나, 가구를 끌어 옮기는 데 먼저 쓴다. 남은 빈 곳(벽지 포함)을 끌면 화면이 움직인다.
    private bool CanDragPanWithLeft(Vector2 screenPos)
    {
        var placement = GameInstance.Model.Placement;
        if (placement.IsPlacing.Value)
            return false;
        if (!placement.IsEditMode.Value)
            return true;
        return !placement.IsDemolishMode.Value && !PlacementModel.CanDragMove(PlaceableObject.FindTopmostAt(mCamera.ScreenToWorldPoint(screenPos)));
    }

    // 팝업이 떠 있거나 로비 화면이 아닐 때는 움직이지 않는다. 가구를 들고 있을 때의 확정/취소 팝업은 예외.
    private bool CanPan()
    {
        if (!mHasFloorBounds)
            return false;
        if (HasBlockingPopup())
            return false;
        if (mViewFrame != null && !mViewFrame.gameObject.activeInHierarchy)
            return false;
        return true;
    }

    private static bool HasBlockingPopup()
    {
        return GameInstance.UI != null && GameInstance.UI.HasOpenPopupExcept(eUIType.PopupPlacementConfirm);
    }

    // step > 0 = 확대(휠 위), step < 0 = 축소(휠 아래).
    private void Zoom(int step)
    {
        if (mPixelPerfect != null && mPixelPerfect.enabled)
        {
            if (mPixelRatio <= 0)
                mPixelRatio = Mathf.Max(1, mPixelPerfect.pixelRatio);

            mPixelRatio = Mathf.Clamp(mPixelRatio + step, Mathf.Max(1, mMinPixelRatio), Mathf.Max(1, mMaxPixelRatio));

            // 기준 해상도 = 화면 / 배율 → PixelPerfectCamera가 계산하는 정수 배율이 정확히 mPixelRatio가 된다.
            mPixelPerfect.refResolutionX = Mathf.Max(2, Screen.width / mPixelRatio / 2 * 2);
            mPixelPerfect.refResolutionY = Mathf.Max(2, Screen.height / mPixelRatio / 2 * 2);
            return;
        }

        if (mCamera != null && mCamera.orthographic)
        {
            mFallbackZoom = Mathf.Clamp(mFallbackZoom * (step > 0 ? mFallbackZoomStep : 1f / mFallbackZoomStep), mFallbackMinZoom, mFallbackMaxZoom);
            mCamera.orthographicSize = mBaseOrthographicSize / mFallbackZoom;
        }
    }

    private void SnapToFloor(WaypointGroup group)
    {
        GameInstance.Model.Floor.SetViewingFloor(group.Order);
        mVillage = group.GetComponent<VillagePlaceView>();
        ApplyBackgroundColor(group.Order);
        ApplyZoomMode(GameInstance.Model.Floor.GetFloorType(group.Order));

        mBaseX = mIsPictureFloor ? group.transform.position.x : mSceneX;
        mFloorY = group.transform.position.y;
        mPanX = mVillage != null ? mVillage.StartX - mBaseX : 0f;
        mPanY = 0f;
        CacheFloorBounds(group);
        ApplyCameraPosition();
    }

    // 층 이동은 전환 연출이 화면을 가린 동안 일어나므로 배경색도 바로 바꾼다.
    private void ApplyBackgroundColor(int floor)
    {
        if (mCamera == null)
            return;

        switch (GameInstance.Model.Floor.GetFloorType(floor))
        {
            case CTable.eFloorType.Terrace: mCamera.backgroundColor = mTerraceSkyColor; break;
            case CTable.eFloorType.Kitchen: mCamera.backgroundColor = mKitchenBgColor; break;
            case CTable.eFloorType.Farm: mCamera.backgroundColor = mFarmBgColor; break;
            case CTable.eFloorType.Ranch: mCamera.backgroundColor = mRanchBgColor; break;
            case CTable.eFloorType.Village: mCamera.backgroundColor = mVillageBgColor; break;
            default: mCamera.backgroundColor = mStoreBgColor; break;
        }
    }

    // 밭·목장·마을에서는 그림이 화면 높이를 꽉 채우게 한다. PixelPerfectCamera는 정수 배율만 써서 창 크기에 따라 빈 곳이 남으므로 꺼 둔다.
    // 카페 층으로 나오면 PixelPerfectCamera가 보던 배율(기준 해상도)로 다시 맞춘다.
    private void ApplyZoomMode(CTable.eFloorType type)
    {
        if (mCamera == null)
            return;

        bool isPicture = type == CTable.eFloorType.Farm || type == CTable.eFloorType.Ranch || mVillage != null;
        bool wasPicture = mIsPictureFloor;
        mIsPictureFloor = isPicture;
        if (mPixelPerfect != null)
            mPixelPerfect.enabled = !isPicture;
        // 밭에서 마을로 바로 가도 그림 높이가 달라지므로 그림 장소에서는 언제나 다시 맞춘다.
        if (isPicture)
            mCamera.orthographicSize = (mVillage != null ? mVillage.PictureBounds.size.y : PICTURE_HEIGHT) * 0.5f;
        else if (wasPicture && mPixelPerfect == null)
            mCamera.orthographicSize = mBaseOrthographicSize / mFallbackZoom;
    }

    // 층의 배치 영역들을 합친 끝(좌우·위아래). 마을은 그림의 좌우 끝이고, 위아래로는 움직이지 않는다.
    private void CacheFloorBounds(WaypointGroup group)
    {
        mHasFloorBounds = false;
        if (mVillage != null)
        {
            var picture = mVillage.PictureBounds;
            mFloorMinX = picture.min.x;
            mFloorMaxX = picture.max.x;
            mFloorMinY = picture.center.y;
            mFloorMaxY = picture.center.y;
            mHasFloorBounds = true;
            return;
        }

        var areas = group.ZoneAreas;
        if (areas == null)
            return;

        foreach (var area in areas)
        {
            if (area == null)
                continue;

            var bounds = area.Bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f)
                continue;

            if (!mHasFloorBounds)
            {
                mFloorMinX = bounds.min.x;
                mFloorMaxX = bounds.max.x;
                mFloorMinY = bounds.min.y;
                mFloorMaxY = bounds.max.y;
                mHasFloorBounds = true;
            }
            else
            {
                mFloorMinX = Mathf.Min(mFloorMinX, bounds.min.x);
                mFloorMaxX = Mathf.Max(mFloorMaxX, bounds.max.x);
                mFloorMinY = Mathf.Min(mFloorMinY, bounds.min.y);
                mFloorMaxY = Mathf.Max(mFloorMaxY, bounds.max.y);
            }
        }
    }

    // 한 축의 이동량을 층 범위 안으로 맞춘다. visMin/visMax = 이동 0일 때 실제로 보이는 월드 구간(액자 안쪽).
    // 이동 0(기준 위치)은 언제나 허용한다(층이 보이는 영역보다 작으면 움직이지 않고 지금처럼 보인다).
    // margin = 층 끝 바깥으로 더 볼 수 있는 여유.
    private float ClampPanAxis(float pan, float visMin, float visMax, float floorMin, float floorMax, float margin)
    {
        if (!mHasFloorBounds)
            return 0f;

        float lo = Mathf.Min(floorMin - margin - visMin, 0f);
        float hi = Mathf.Max(floorMax + margin - visMax, 0f);
        return Mathf.Clamp(pan, lo, hi);
    }

    // 기준 위치 + 이동 + 액자 보정. 액자 안쪽 중심(u, v)에 기준 위치가 보이려면 카메라를 (0.5 - u) * 보이는 폭만큼 옮긴다.
    private void ApplyCameraPosition()
    {
        if (mCamera == null) return;

        var offset = Vector2.zero;
        float width = 0f;
        float height = 0f;
        var visible = new Rect(0f, 0f, 1f, 1f);
        if (mCamera.orthographic)
        {
            height = mCamera.orthographicSize * 2f;
            width = height * mCamera.aspect;

            // 로비 UI가 닫혀 있는 동안은 액자를 잴 수 없으니 카메라를 그대로 둔다.
            if (mViewFrame != null && !mViewFrame.TryGetInnerViewportRect(out visible))
                return;

            offset = new Vector2((0.5f - visible.center.x) * width, (0.5f - visible.center.y) * height);
        }

        // 이동 0일 때 카메라 위치와, 그때 보이는 월드 구간.
        float camX = mBaseX + offset.x;
        // 마을은 그림 아래 끝을 보이는 영역 아래 끝에 맞춘다(위쪽은 상단 바에 가려져도 된다).
        float camY = mVillage != null ? mVillage.PictureBounds.min.y + (0.5f - visible.yMin) * height : mFloorY + offset.y;
        mPanX = ClampPanAxis(mPanX, camX + (visible.xMin - 0.5f) * width, camX + (visible.xMax - 0.5f) * width,
            mFloorMinX, mFloorMaxX, mVillage != null ? 0f : mPanMargin);
        mPanY = ClampPanAxis(mPanY, camY + (visible.yMin - 0.5f) * height, camY + (visible.yMax - 0.5f) * height,
            mFloorMinY, mFloorMaxY, mVillage != null ? 0f : mPanMargin);
        if (mVillage != null)
            mPanY = 0f;

        var pos = mCamera.transform.position;
        float x = camX + mPanX;
        float y = camY + mPanY;

        // 픽셀 퍼펙트 카메라면 에셋 1픽셀 단위로 맞춰 그림이 떨리지 않게 한다.
        if (mPixelPerfect != null && mPixelPerfect.enabled && mPixelPerfect.assetsPPU > 0)
        {
            float ppu = mPixelPerfect.assetsPPU;
            x = Mathf.Round(x * ppu) / ppu;
            y = Mathf.Round(y * ppu) / ppu;
        }

        var target = new Vector3(x, y, pos.z);
        if (pos != target)
            mCamera.transform.position = target;
        if (mVillage != null)
            mVillage.ScrollForest(x + (visible.xMin - 0.5f) * width, x + (visible.xMax - 0.5f) * width);
    }

    private WaypointGroup FindGroupByFloor(int floor)
    {
        if (GameInstance.WayPoint == null) return null;

        foreach (var group in GameInstance.WayPoint.WaypointGroups)
        {
            if (group != null && group.Order == floor)
                return group;
        }
        return null;
    }
}
