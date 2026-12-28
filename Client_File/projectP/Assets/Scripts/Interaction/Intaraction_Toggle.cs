using UniRx;
using UnityEngine;

// 켜짐/꺼짐 두 가지 그림이 있는 꾸미기 가구(조명·벽난로·커튼·창문). 누르면 바로 바뀌고, 바꾼 상태는 배치 기록에 저장된다.
// 켜짐 그림은 아트 설정(FurnitureVisualData)의 그림이고, 꺼짐 그림만 여기에 넣는다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Toggle : MonoBehaviour, IFurnitureStateSprite, IPlacedBehaviour, IFurnitureTap
{
    private enum eToggleMode
    {
        Manual,     // 평소 켜짐. 눌러서만 바뀐다(벽난로·커튼).
        NightLight, // 밤에 켜지고 낮에 꺼진다. 눌러서 바꾸면 다음 낮밤이 바뀔 때까지 유지된다(조명).
        DayPicture, // 낮밤에 맞춰 그림만 바뀐다. 눌러서 바꿀 수 없다(창문).
    }

    [SerializeField] private eToggleMode mMode;
    [Tooltip("꺼짐 그림(꺼진 조명·불 없는 벽난로·닫힌 커튼·밤 창문).")]
    [SerializeField] private Sprite mOffSprite;
    [Tooltip("켜져 있을 때만 보이는 빛번짐(조명). 없으면 비워 둔다.")]
    [SerializeField] private SpriteRenderer mGlow;

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private PlaceableObject mPlaceable;
    private int mPlacementId = -1;
    private bool mIsNight;

    // 켜져 있거나 아직 놓이지 않았으면 null → PlaceableObject는 아트 설정 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mPlacementId < 0 || IsOn ? null : mOffSprite;

    private bool IsOn
    {
        get
        {
            var state = GameInstance.Model.Placement.GetSwitch(mPlacementId);
            if (state != eFurnitureSwitch.Auto)
                return state == eFurnitureSwitch.On;
            return mMode == eToggleMode.Manual || mIsNight == (mMode == eToggleMode.NightLight);
        }
    }

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void OnDestroy() => mSubscription.Dispose();

    public void OnPlaced(int placementId)
    {
        mPlacementId = placementId;
        mIsNight = GameInstance.DayNight.IsNight.Value;
        RefreshPicture();
        // 처음 값은 위에서 썼다. 여기서 받으면 저장된 상태가 불러오자마자 풀린다.
        mSubscription.Disposable = mMode == eToggleMode.Manual ? null : GameInstance.DayNight.IsNight.SkipLatestValueOnSubscribe().Subscribe(OnNightChanged);
    }

    public void OnRemoved(int placementId)
    {
        mPlacementId = -1;
        mSubscription.Disposable = null;
    }

    // 눌러서 바꾼다. 눌러서 바꿀 수 없는 가구면 카드를 연다.
    public bool HandleTap()
    {
        if (mPlacementId < 0 || mMode == eToggleMode.DayPicture)
            return false;

        GameInstance.Model.Placement.SetSwitch(mPlacementId, IsOn ? eFurnitureSwitch.Off : eFurnitureSwitch.On);
        RefreshPicture();
        GameInstance.Save.RequestSave();
        return true;
    }

    // 켜짐·꺼짐 그림과 빛번짐을 지금 상태로 맞춘다.
    private void RefreshPicture()
    {
        mPlaceable.RefreshOrientationSprite();
        if (mGlow != null)
            mGlow.enabled = CurrentSprite == null;
    }

    private void OnNightChanged(bool isNight)
    {
        mIsNight = isNight;
        GameInstance.Model.Placement.SetSwitch(mPlacementId, eFurnitureSwitch.Auto);
        RefreshPicture();
    }
}
