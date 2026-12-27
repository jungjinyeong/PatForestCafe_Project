using UnityEngine;

// 조리실 가공 시설(버터·크림 공방, 치즈공방, 맷돌 공방) — 가공하는 동안 막대와 일하는 그림을, 받을 보너스·없는 직원·부족한 재료는 말풍선으로 알린다.
// 어느 시설인지는 놓인 가구의 Tid로 KitchenFacility.csv에서 찾는다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_KitchenFacility : MonoBehaviour, IPlacedBehaviour, IFurnitureStateSprite
{
    private static readonly Color LOCKED_COLOR = new Color(0.25f, 0.18f, 0.14f, 1f);

    [Tooltip("이 시설을 맡은 직원이 서는 자리.")]
    [SerializeField] private StaffSpot mStaffSpot;

    [Tooltip("가공품마다 일하는 그림. 비워 두면 아트 설정의 그림 그대로 있다.")]
    [SerializeField] private KitchenWorkVisual mWorkVisual;

    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(1.5f, 0.1875f);

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 2.1f, 0f);

    private PlaceableObject mPlaceable;
    private WorldGaugeBar mGauge;
    private WorldBadge mBadge;

    public KitchenFacilityData Data { get; private set; }
    // 지금 보여 줄 일하는 그림. 쉬는 동안은 null(아트 설정의 그림).
    public Sprite CurrentSprite { get; private set; }
    // 조작판(UIKitchenPanel)이 붙어 있는 동안에는 같은 내용의 말풍선을 숨긴다.
    public bool IsPanelOpen { get; set; }

    // 지금 하는 단계의 이름(볼에서 젓기 …). 일하지 않거나 정해 둔 이름이 없으면 null.
    public string StepName
    {
        get
        {
            var step = GetStep();
            return step != null && !string.IsNullOrEmpty(step.TextKey) ? Localize.Get(step.TextKey) : null;
        }
    }

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void Update()
    {
        if (Data == null)
            return;

        mGauge ??= new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.GREEN);
        mGauge.SetVisible(Data.IsWorking);
        if (Data.IsWorking)
            mGauge.SetRatio(Data.Ratio);

        RefreshSprite();
        mPlaceable.SetTint(Data.IsUnlocked.Value ? Color.white : LOCKED_COLOR);
        // 받을 보너스가 있으면 시설이 뛴다.
        mPlaceable.SetHopHeight(Data.IsBonusPending.Value ? WorldMotion.Hop() : 0f);
        RefreshBadge();
    }

    public void OnPlaced(int placementId)
    {
        bool isFirst = Data == null;
        Data = GameInstance.Model.Kitchen.GetByFurniture(mPlaceable.FurnitureTid);
        if (isFirst && Data != null && mStaffSpot != null)
            mStaffSpot.Init(Data.Post);
    }

    public void OnRemoved(int placementId) => Data = null;

    // 직원이 없으면 하던 일도 멈춰 있다.
    private KitchenWorkVisual.Step GetStep() =>
        mWorkVisual != null && Data != null && Data.State.Value == eKitchenState.Processing && Data.IsWorking ? mWorkVisual.GetStep(Data.BatchTid, Data.Ratio) : null;

    private void RefreshSprite()
    {
        var sprite = GetStep()?.CurrentFrame;
        if (CurrentSprite == sprite)
            return;
        CurrentSprite = sprite;
        mPlaceable.RefreshOrientationSprite();
    }

    private void RefreshBadge()
    {
        var storage = GameInstance.Model.Storage;
        if (IsPanelOpen)
            mBadge?.Hide();
        else if (!Data.IsUnlocked.Value)
            Show(GameIcons.Get("world_lock"), false, eBadgeMark.None);
        else if (Data.IsBonusPending.Value)
            Show(storage.GetIcon(Data.LastTid), true, eBadgeMark.Star, TextFormat.Gain(Data.LastYield));
        else if (Data.IsWorking)
            mBadge?.Hide();
        else if (Data.State.Value == eKitchenState.NoStaff)
            Show(GameIcons.Get("world_staff"), true, eBadgeMark.Bang);
        else if (Data.State.Value == eKitchenState.LackRaw && Data.LackTid != 0)
            Show(storage.GetIcon(Data.LackTid), true, eBadgeMark.Bang);
        else
            mBadge?.Hide();
    }

    private void Show(Sprite icon, bool isYellow, eBadgeMark mark, string text = null)
    {
        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        mBadge?.Show(icon, isYellow, mark, text);
    }
}
