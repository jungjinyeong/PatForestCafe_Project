using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 위에서부터 급한 순서. 같은 단계 안에서도 이 순서로 보인다.
public enum eAlertType
{
    StorageFull,        // 창고가 가득 차 생산·굽기가 멈춤
    IngredientShort,    // 재료가 없어 메뉴가 품절
    ProcessShort,       // 재료가 모자라 오븐·가공 시설이 쉼
    NoStaff,            // 직원이 없어 멈춤
    NewOrder,           // 새 배달 요청
    OvenDone,           // 오븐 완성
    Review,             // 도착한 리뷰
    StockIn,            // 재료 입고(게임 1시간마다 한 줄)
}

public enum eAlertLevel
{
    High,
    Normal,
    Low,
}

// 알림 패널 한 줄.
public class AlertData
{
    public eAlertType Type;
    // 재료·빵 Tid, 직원 자리(eStaffPost), 오븐 배치 id 등 종류마다 다르다.
    public int Key;
    public string Text;
    public UnityEngine.Sprite Icon;
    public bool IsRead;

    public eAlertLevel Level => Type <= eAlertType.NoStaff ? eAlertLevel.High
        : Type <= eAlertType.Review ? eAlertLevel.Normal : eAlertLevel.Low;
}

// 해결할 일과 최근 소식. 멈춘 곳은 지금 상태에서 바로 만들고(해결되면 저절로 사라짐), 완성·리뷰·입고는 일이 생길 때 남긴다.
public class AlertModel : IModelBase
{
    private const float REFRESH_INTERVAL = 0.5f;
    // 새 배달 요청은 몇 건이든 한 줄이다. 건수가 줄어도 읽음 표시가 남고, 새로 오면 지운다.
    private static readonly (eAlertType type, int key) NEW_ORDER = (eAlertType.NewOrder, 0);

    private readonly CompositeDisposable mDisposables = new CompositeDisposable();
    private readonly List<AlertData> mAlerts = new List<AlertData>();
    // 이미 눌러 본 줄. 해결되면 지워서 다시 생겼을 때 새 알림으로 센다.
    private readonly HashSet<(eAlertType type, int key)> mReadKeys = new HashSet<(eAlertType type, int key)>();
    // 상태로 만들지 않고 일이 생길 때 남기는 줄(오븐 완성·리뷰·입고).
    private readonly List<AlertData> mEvents = new List<AlertData>();
    // 오늘 영업 중에 멈춰 있던 시간(초). 정산 영수증의 '살펴볼 것'을 고르는 데 쓴다. 저장하지 않는다.
    private readonly Dictionary<(eAlertType type, int key), float> mStoppedSeconds = new Dictionary<(eAlertType type, int key), float>();
    private float mRefreshLeft;
    private int mStockInCount;
    private double mStockInNextAt;
    private string mSignature = string.Empty;

    // 급한 순서로 최대 Balance.AlertMax줄.
    public IReadOnlyList<AlertData> Alerts => mAlerts;
    public AlertData Top => mAlerts.Count > 0 ? mAlerts[0] : null;
    // 아직 보지 않은 해결할 알림 수(알림 아이콘의 빨간 숫자).
    public int UnreadCount => mAlerts.Count(a => !a.IsRead && a.Level != eAlertLevel.Low);

    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    // 화면 위쪽에 잠깐 뜨는 안내 한 줄. 목록에는 남지 않는다. isRefusal = 할 수 없는 까닭("굽는 중에는 옮길 수 없어요").
    public IObservable<(string text, bool isRefusal)> Toasted => mToasted;
    private readonly Subject<(string text, bool isRefusal)> mToasted = new Subject<(string text, bool isRefusal)>();

    public void Init() { }

    public void ShowToast(string text) => mToasted.OnNext((text, false));

    public void ShowRefusal(string reason) => mToasted.OnNext((reason, true));

    // 아직 해결되지 않은 문제 가운데 오늘 가장 오래 멈춰 있던 것. 없으면 null.
    public AlertData GetLongestProblem() => mAlerts.Where(a => a.Level == eAlertLevel.High)
        .OrderByDescending(a => mStoppedSeconds.TryGetValue((a.Type, a.Key), out float seconds) ? seconds : 0f).FirstOrDefault();

    // 다른 모델이 모두 준비되고 저장을 읽은 뒤 한 번 부른다(SimulationManager.Init).
    public void Bind()
    {
        GameInstance.Model.Oven.Baked.Subscribe(b => AddOvenDone(b.oven, b.tid, b.count)).AddTo(mDisposables);
        GameInstance.Model.Delivery.ReviewArrived.Subscribe(AddReview).AddTo(mDisposables);
        GameInstance.Model.Delivery.OrderArrived.Subscribe(_ => mReadKeys.Remove(NEW_ORDER)).AddTo(mDisposables);
        GameInstance.Model.Storage.StockedIn.Subscribe(s => mStockInCount += s.count).AddTo(mDisposables);
        GameInstance.Model.Business.Day.Skip(1).Subscribe(_ => mStoppedSeconds.Clear()).AddTo(mDisposables);
        mStockInNextAt = GameInstance.Time.PlayTime + 1f / BusinessModel.HoursPerSecond;
        Refresh();
    }

    public void Tick(float dt)
    {
        if (GameInstance.Time.PlayTime >= mStockInNextAt)
        {
            mStockInNextAt = GameInstance.Time.PlayTime + 1f / BusinessModel.HoursPerSecond;
            FlushStockIn();
        }

        mRefreshLeft -= dt;
        if (mRefreshLeft > 0f)
            return;
        mRefreshLeft = REFRESH_INTERVAL;
        Refresh();
        if (GameInstance.Model.Business.State.Value == eBusinessState.Open && !GameInstance.Time.IsBusinessPaused)
            CountStopped(REFRESH_INTERVAL);
    }

    private void CountStopped(float seconds)
    {
        foreach (var alert in mAlerts.Where(a => a.Level == eAlertLevel.High))
        {
            mStoppedSeconds.TryGetValue((alert.Type, alert.Key), out float total);
            mStoppedSeconds[(alert.Type, alert.Key)] = total + seconds;
        }
    }

    // 누른 줄은 읽음 처리한다. 완성·리뷰는 눌러 보면 사라진다.
    public void MarkRead(AlertData alert)
    {
        if (alert == null)
            return;

        if (alert.Type == eAlertType.OvenDone || alert.Type == eAlertType.Review)
            mEvents.Remove(alert);
        else
            mReadKeys.Add((alert.Type, alert.Key));
        Refresh();
    }

    #region 줄 만들기

    private void Refresh()
    {
        var all = new List<AlertData>();
        AddStorageFull(all);
        AddShortages(all);
        AddNoStaff(all);

        int orders = GameInstance.Model.Delivery.NewOrderCount;
        if (orders > 0)
            Add(all, NEW_ORDER.type, NEW_ORDER.key, Localize.Format("Alert_NewOrder", orders), null);

        all.AddRange(mEvents);

        // 해결된 줄의 읽음 표시는 지운다.
        mReadKeys.RemoveWhere(k => !all.Any(a => a.Type == k.type && a.Key == k.key));

        mAlerts.Clear();
        mAlerts.AddRange(all.OrderBy(a => (int)a.Type).Take(Balance.AlertMax));

        string signature = string.Join("|", mAlerts.Select(a => $"{a.Type}:{a.Key}:{a.IsRead}:{a.Text}"));
        if (signature == mSignature)
            return;
        mSignature = signature;
        mChanged.OnNext(Unit.Default);
    }

    private void Add(List<AlertData> list, eAlertType type, int key, string text, UnityEngine.Sprite icon)
    {
        list.Add(new AlertData { Type = type, Key = key, Text = text, Icon = icon, IsRead = mReadKeys.Contains((type, key)) });
    }

    private void AddStorageFull(List<AlertData> list)
    {
        var tids = new List<int>();
        foreach (var slot in GameInstance.Model.Farm.GetAllSlots())
        {
            if (slot.State.Value == eFarmSlotState.Paused && !tids.Contains(slot.ItemTid.Value))
                tids.Add(slot.ItemTid.Value);
        }
        foreach (var oven in GameInstance.Model.Oven.Ovens)
        {
            if (oven.State.Value == eOvenState.WaitStorage && !tids.Contains(oven.DoneTid))
                tids.Add(oven.DoneTid);
        }
        foreach (int tid in tids)
            Add(list, eAlertType.StorageFull, tid, Localize.Format("Alert_StorageFull", GameInstance.Model.Storage.GetName(tid)), GameInstance.Model.Storage.GetIcon(tid));
    }

    private void AddShortages(List<AlertData> list)
    {
        // 재료 → 그 재료가 없어 품절된 음료 수. 많이 막힌 재료부터 보여 준다.
        var soldOut = new Dictionary<int, int>();
        foreach (int drinkTid in GameInstance.Model.RecipeBook.GetDiscoveredTids())
        {
            if (GameInstance.Model.Drink.Get(drinkTid) == null)
                continue;
            foreach (int tid in GameInstance.Model.Drink.GetLackingIngredients(drinkTid))
            {
                soldOut.TryGetValue(tid, out int count);
                soldOut[tid] = count + 1;
            }
        }
        foreach (var pair in soldOut.OrderByDescending(p => p.Value))
        {
            Add(list, eAlertType.IngredientShort, pair.Key, Localize.Format("Alert_IngredientShort", GameInstance.Model.Storage.GetName(pair.Key), pair.Value),
                GameInstance.Model.Storage.GetIcon(pair.Key));
        }

        var lacking = new List<int>();
        foreach (var oven in GameInstance.Model.Oven.Ovens)
        {
            if (oven.State.Value == eOvenState.LackProcessed && oven.Bread != null && !lacking.Contains(oven.Bread.ProcessedTid))
                lacking.Add(oven.Bread.ProcessedTid);
        }
        foreach (int tid in lacking)
            Add(list, eAlertType.ProcessShort, tid, Localize.Format("Alert_OvenShort", GameInstance.Model.Storage.GetName(tid)), GameInstance.Model.Storage.GetIcon(tid));

        foreach (var facility in GameInstance.Model.Kitchen.Facilities)
        {
            int tid = facility.LackTid;
            if (!facility.IsUnlocked.Value || facility.State.Value != eKitchenState.LackRaw || tid == 0 || lacking.Contains(tid) || soldOut.ContainsKey(tid))
                continue;
            lacking.Add(tid);
            Add(list, eAlertType.ProcessShort, tid, Localize.Format("Alert_KitchenShort", GameInstance.Model.Storage.GetName(tid), facility.Row.Name),
                GameInstance.Model.Storage.GetIcon(tid));
        }
    }

    private void AddNoStaff(List<AlertData> list)
    {
        var staff = GameInstance.Model.Staff;
        foreach (var post in staff.GetOpenPosts())
        {
            if (staff.GetWorker(post) == null && StaffModel.HasWork(post))
                Add(list, eAlertType.NoStaff, (int)post, Localize.Format("Alert_NoStaff", StaffModel.GetPostName(post)), null);
        }
    }

    // 같은 종류끼리 묶는다: 아직 보지 않은 완성 줄이 있으면 그 줄을 갈아 끼운다.
    private void AddOvenDone(OvenData oven, int breadTid, int count)
    {
        mEvents.RemoveAll(e => e.Type == eAlertType.OvenDone);
        mEvents.Add(new AlertData
        {
            Type = eAlertType.OvenDone,
            Key = oven.PlacementId,
            Text = Localize.Format("Alert_OvenDone", GameInstance.Model.Storage.GetName(breadTid), count),
            Icon = GameInstance.Model.Storage.GetIcon(breadTid),
        });
        Refresh();
    }

    private void AddReview(DeliveryReviewData review)
    {
        mEvents.RemoveAll(e => e.Type == eAlertType.Review);
        mEvents.Add(new AlertData
        {
            Type = eAlertType.Review,
            Key = review.OrderNo,
            Text = Localize.Format("Alert_Review", GameInstance.Model.Drink.GetBaseName(review.DrinkTid), review.Stars),
        });
        Refresh();
    }

    private void FlushStockIn()
    {
        mEvents.RemoveAll(e => e.Type == eAlertType.StockIn);
        if (mStockInCount > 0)
            mEvents.Add(new AlertData { Type = eAlertType.StockIn, Text = Localize.Format("Alert_StockIn", mStockInCount) });
        mStockInCount = 0;
        Refresh();
    }

    #endregion

    public void Dispose()
    {
        mDisposables.Dispose();
        mAlerts.Clear();
        mEvents.Clear();
        mReadKeys.Clear();
        mStoppedSeconds.Clear();
        mChanged.Dispose();
        mToasted.Dispose();
    }
}
