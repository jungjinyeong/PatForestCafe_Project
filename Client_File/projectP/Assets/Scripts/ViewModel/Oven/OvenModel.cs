using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;

// 오븐. 놓인 오븐마다 트레이 수와 굽는 빵이 따로다. 영업 중에만 굽고, 다 구운 빵은 창고로 들어간다(타거나 사라지지 않음).
public partial class OvenModel : IModelBase
{
    private readonly Dictionary<int, OvenData> mOvens = new Dictionary<int, OvenData>();
    // 치워 둔 오븐. 트레이 업그레이드와 고른 빵이 남아 있어 다시 놓으면 이어 쓴다.
    private readonly List<StoredOven> mStoredOvens = new List<StoredOven>();

    private struct StoredOven
    {
        // 치우기 전의 배치 id. 되돌리기로 같은 배치가 돌아왔는지 본다. 세이브에서 읽은 것은 -1.
        public int PlacementId;
        public int TrayCount;
        public int BreadTid;
        public int Quantity;
    }

    public IReadOnlyCollection<OvenData> Ovens => mOvens.Values;

    // 놓을 수 있는 오븐 수(똘이의 시설 업그레이드로 늘린다).
    public IReadOnlyReactiveProperty<int> OvenMax => mOvenMax;
    private readonly ReactiveProperty<int> mOvenMax = new ReactiveProperty<int>(1);

    // 빵이 다 구워진 순간. 값 = (오븐, 빵 Tid, 구운 수).
    public IObservable<(OvenData oven, int tid, int count)> Baked => mBaked;
    private readonly Subject<(OvenData oven, int tid, int count)> mBaked = new Subject<(OvenData oven, int tid, int count)>();

    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init()
    {
        mOvenMax.Value = CafeModel.GetStageRow(1)?.OvenMax ?? 1;
    }

    public OvenData Get(int placementId) => mOvens.TryGetValue(placementId, out var oven) ? oven : null;

    public void Dispose()
    {
        foreach (var oven in mOvens.Values)
            oven.Dispose();
        mOvens.Clear();
        mStoredOvens.Clear();
        mOvenMax.Dispose();
        mBaked.Dispose();
        mChanged.Dispose();
    }
}
