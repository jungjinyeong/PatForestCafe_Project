using UnityEngine;
using UnityEngine.Rendering.Universal;

// 프롤로그 동안 메인 카메라를 가까이 당겨 나고를 따라간다. 이야기에 따라 다른 곳을 보더라도 나고는 늘 화면 안에 둔다.
// 로비 카메라(LobbyFloorCameraController)는 카메라의 처음 위치를 한 번만 재므로, 로비를 열기 전에 Restore로 원래 값을 되돌려야 한다.
public class PrologueCamera
{
    // 로비(960×540)보다 두 배 가까이 본다.
    private const int REF_WIDTH = 480;
    private const int REF_HEIGHT = 270;
    // 도트에 맞춘 반올림과 흔들림에도 나고 그림이 잘리지 않게 두는 여유(칸).
    private const float NAGO_MARGIN = 5f / 32f;
    // 보는 곳이 바뀔 때 따라가는 빠르기.
    private const float FOLLOW_RATE = 6f;
    private const float SHAKE_SECONDS = 0.25f;
    private const float SHAKE_DISTANCE = 3f / 32f;

    private readonly Camera mCamera;
    private readonly PixelPerfectCamera mPixelPerfect;
    private readonly UniversalAdditionalCameraData mCameraData;
    // 이 밖은 비추지 않는다.
    private Bounds mBounds;
    private Vector2 mCenter;
    private float mShakeLeft;

    private readonly Vector3 mOriginPosition;
    private readonly float mOriginSize;
    private readonly int mOriginRefX;
    private readonly int mOriginRefY;
    private readonly bool mOriginPostProcessing;

    public Camera Camera => mCamera;
    // 지금 보이는 범위(월드).
    public Rect View { get; private set; }

    public PrologueCamera(Camera camera)
    {
        mCamera = camera;
        mPixelPerfect = camera.GetComponent<PixelPerfectCamera>();
        mCameraData = camera.GetUniversalAdditionalCameraData();
        mOriginPostProcessing = mCameraData.renderPostProcessing;
        mOriginPosition = camera.transform.position;
        mOriginSize = camera.orthographicSize;
        mOriginRefX = mPixelPerfect.refResolutionX;
        mOriginRefY = mPixelPerfect.refResolutionY;

        mPixelPerfect.refResolutionX = REF_WIDTH;
        mPixelPerfect.refResolutionY = REF_HEIGHT;
    }

    // 다른 곳으로 바로 옮긴다(따라가는 움직임 없이).
    public void MoveTo(Bounds bounds, Vector2 center)
    {
        mBounds = bounds;
        mCenter = center;
    }

    // focus를 가운데에 두되 범위 밖은 비추지 않고, 나고 그림(nago)이 화면을 벗어나지 않게 한다. 나고가 안 보이는 장면이면 nago가 null이다.
    public void Follow(Vector2 focus, Bounds? nago, float dt)
    {
        float ppu = mPixelPerfect.assetsPPU;
        // PixelPerfectCamera가 렌더 직전에 정할 크기를 미리 구한다(기준 해상도를 막 바꾼 프레임에도 맞게).
        int ratio = Mathf.Max(1, Mathf.Min(Screen.width / REF_WIDTH, Screen.height / REF_HEIGHT));
        float halfHeight = Screen.height * 0.5f / (ratio * ppu);
        float halfWidth = Screen.width * 0.5f / (ratio * ppu);
        mCamera.orthographicSize = halfHeight;

        mCenter = Vector2.Lerp(mCenter, focus, 1f - Mathf.Exp(-FOLLOW_RATE * dt));
        mCenter.x = ClampAxis(mCenter.x, mBounds.min.x, mBounds.max.x, halfWidth);
        mCenter.y = ClampAxis(mCenter.y, mBounds.min.y, mBounds.max.y, halfHeight);
        if (nago.HasValue)
        {
            var picture = nago.Value;
            picture.Expand(NAGO_MARGIN * 2f);
            mCenter.x = Mathf.Clamp(mCenter.x, picture.max.x - halfWidth, picture.min.x + halfWidth);
            mCenter.y = Mathf.Clamp(mCenter.y, picture.max.y - halfHeight, picture.min.y + halfHeight);
        }

        mShakeLeft = Mathf.Max(0f, mShakeLeft - dt);
        float shake = mShakeLeft > 0f ? Mathf.Sin(mShakeLeft * 80f) * SHAKE_DISTANCE * (mShakeLeft / SHAKE_SECONDS) : 0f;
        var position = new Vector2(Mathf.Round(mCenter.x * ppu) / ppu, Mathf.Round((mCenter.y + shake) * ppu) / ppu);
        mCamera.transform.position = new Vector3(position.x, position.y, mOriginPosition.z);
        View = new Rect(position.x - halfWidth, position.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
    }

    // 로비의 시간대 색 보정을 쓸지. 밤거리는 그림에 저녁과 밤 색이 이미 들어 있어 끈다.
    public void SetPostProcessing(bool isOn) => mCameraData.renderPostProcessing = isOn && mOriginPostProcessing;

    // 무거운 것이 떨어졌을 때 위아래로 조금 흔들린다.
    public void Shake() => mShakeLeft = SHAKE_SECONDS;

    public void Restore()
    {
        if (mCamera == null)
            return;

        mPixelPerfect.refResolutionX = mOriginRefX;
        mPixelPerfect.refResolutionY = mOriginRefY;
        mCameraData.renderPostProcessing = mOriginPostProcessing;
        mCamera.orthographicSize = mOriginSize;
        mCamera.transform.position = mOriginPosition;
    }

    private static float ClampAxis(float value, float min, float max, float half) =>
        max - min <= half * 2f ? (min + max) * 0.5f : Mathf.Clamp(value, min + half, max - half);
}
