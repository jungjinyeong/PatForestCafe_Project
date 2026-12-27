using System.Collections.Generic;
using Extension;
using UnityEngine;

// 주문받은 음료 한 잔. 재료는 주문할 때 이미 썼고, 만드는 시간이 지나면 픽업대에 놓인다.
public class PickupDrink
{
    public int DrinkTid;
    public float Left;
    public bool IsDone => Left <= 0f;
}

// 음료 픽업대 — 계산대에서 주문한 음료가 만들어지는 동안 막대를, 다 되면 컵을 보여 준다. 여러 잔을 함께 만든다.
public class Intaraction_PickupTable : MonoBehaviour, IPlacedBehaviour
{
    // 기다리는 자리: 픽업대 앞에서 오른쪽으로 번갈아 한 줄씩 뒤로.
    private const int WAIT_COLUMNS = 2;

    private static readonly List<Intaraction_PickupTable> mAll = new List<Intaraction_PickupTable>();

    [Header("Cups")]
    [Tooltip("완성된 컵이 놓이는 자리(왼쪽부터).")]
    [SerializeField] private SpriteRenderer[] mCupRenderers;

    [Header("Wait")]
    [SerializeField] private Waypoint mWaitPoint;
    [SerializeField] private Vector2 mWaitSpacing = new Vector2(0.8f, 0.7f);

    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(0.875f, 0.1875f);

    [Header("Delivery Dove")]
    [Tooltip("배달 둘기가 앉아 기다리는 자리(발끝, 놓인 컵 뒤).")]
    [SerializeField] private Vector3 mDoveOffset = new Vector3(0f, 0.5f, 0f);

    private readonly List<PickupDrink> mDrinks = new List<PickupDrink>();
    private readonly List<object> mWaiters = new List<object>();
    private WorldGaugeBar mGauge;
    private int mPlacementId = -1;

    // 만드는 중이거나 아직 가져가지 않은 음료(카드에 보여 준다).
    public IReadOnlyList<PickupDrink> Drinks => mDrinks;
    public Waypoint WaitPoint => mWaitPoint;
    public Vector3 DovePerch => transform.position + mDoveOffset;

    private void OnEnable() => mAll.Add(this);

    private void OnDisable() => mAll.Remove(this);

    private void Update()
    {
        float dt = GameInstance.Time != null ? GameInstance.Time.WorldDelta : 0f;
        if (mDrinks.Count == 0 || dt <= 0f)
            return;

        // 막대는 가장 먼저 주문한, 아직 만드는 중인 음료를 보여 준다.
        PickupDrink making = null;
        bool isAnyDone = false;
        foreach (var drink in mDrinks)
        {
            if (drink.IsDone)
                continue;
            drink.Left -= dt;
            isAnyDone |= drink.IsDone;
            if (!drink.IsDone)
                making ??= drink;
        }

        mGauge?.SetVisible(making != null);
        if (making != null)
            mGauge?.SetRatio(1f - making.Left / Mathf.Max(0.01f, Balance.DrinkTime));
        if (isAnyDone)
            RefreshCups();
    }

    public void OnPlaced(int placementId)
    {
        mPlacementId = placementId;
        RefreshCups();
    }

    public void OnRemoved(int placementId) => mPlacementId = -1;

    // 그 층의 픽업대. 유저가 들고 옮기는 중이어도 찾는다.
    public static Intaraction_PickupTable GetOnFloor(int floor)
    {
        foreach (var table in mAll)
        {
            if (table.mPlacementId >= 0 && GameInstance.Model.Placement.GetFloorOf(table.mPlacementId) == floor)
                return table;
        }
        return null;
    }

    public PickupDrink AddOrder(int drinkTid)
    {
        mGauge ??= new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.YELLOW);
        var drink = new PickupDrink { DrinkTid = drinkTid, Left = Balance.DrinkTime };
        mDrinks.Add(drink);
        return drink;
    }

    // 손님이 다 된 음료를 가져가거나, 받지 않고 떠났을 때.
    public void Remove(PickupDrink drink)
    {
        if (mDrinks.Remove(drink))
            RefreshCups();
        if (mDrinks.Count == 0)
            mGauge?.SetVisible(false);
    }

    public Vector3 JoinWaiting(object owner)
    {
        int index = mWaiters.IndexOf(owner);
        if (index < 0)
            index = mWaiters.IndexOf(null);
        if (index < 0)
        {
            index = mWaiters.Count;
            mWaiters.Add(null);
        }
        mWaiters[index] = owner;

        var front = mWaitPoint != null ? mWaitPoint.transform.position : transform.position;
        return front + new Vector3(index % WAIT_COLUMNS * mWaitSpacing.x, -(index / WAIT_COLUMNS) * mWaitSpacing.y, 0f);
    }

    public void LeaveWaiting(object owner)
    {
        int index = mWaiters.IndexOf(owner);
        if (index >= 0)
            mWaiters[index] = null;
    }

    private void RefreshCups()
    {
        if (mCupRenderers == null)
            return;

        int index = 0;
        foreach (var drink in mDrinks)
        {
            if (!drink.IsDone)
                continue;
            if (index >= mCupRenderers.Length)
                break;
            var row = GameInstance.Model.Drink.Get(drink.DrinkTid)?.MenuItemRow;
            mCupRenderers[index].sprite = row != null ? ExtensionUI.GetAtlasSprite(row.Atlas, row.Icon) : null;
            mCupRenderers[index].gameObject.SetActive(true);
            index++;
        }
        for (; index < mCupRenderers.Length; index++)
            mCupRenderers[index].gameObject.SetActive(false);
    }
}
