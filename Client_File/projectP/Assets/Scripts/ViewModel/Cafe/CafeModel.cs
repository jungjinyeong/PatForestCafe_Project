using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 카페 단계(1~3)와 경험치. 단계마다 손님 수, 슬롯·시설·오븐·직원 한도가 늘어난다(Stage.csv).
// 명성(레벨)은 기획이 정해지면 이 자리를 바꾼다.
public partial class CafeModel : IModelBase
{
    public IReadOnlyReactiveProperty<int> Stage => mStage;
    private readonly ReactiveProperty<int> mStage = new ReactiveProperty<int>(1);

    // 처음부터 쌓인 경험치.
    public IReadOnlyReactiveProperty<int> Exp => mExp;
    private readonly ReactiveProperty<int> mExp = new ReactiveProperty<int>(0);

    public void Init() { }

    // 단계 순서대로.
    public static List<StageRow> GetStages()
    {
        var table = GameInstance.Table?.GetTable<StageRow>();
        return table == null ? new List<StageRow>() : table.All.Values.OrderBy(r => r.Tid).ToList();
    }

    public static StageRow GetStageRow(int stage) => stage > 0 ? GameInstance.Table?.Get<StageRow>(stage) : null;

    public StageRow StageRow => GetStageRow(mStage.Value);
    public StageRow NextStageRow => GetStageRow(mStage.Value + 1);
    public bool IsMaxStage => NextStageRow == null;

    // 다음 단계까지의 진행도(0~1). 마지막 단계면 1.
    public float ExpRatio
    {
        get
        {
            var next = NextStageRow;
            if (next == null)
                return 1f;
            int from = StageRow?.NeedExp ?? 0;
            int need = next.NeedExp - from;
            return need > 0 ? UnityEngine.Mathf.Clamp01((mExp.Value - from) / (float)need) : 1f;
        }
    }

    public void Dispose()
    {
        mStage.Dispose();
        mExp.Dispose();
    }
}
