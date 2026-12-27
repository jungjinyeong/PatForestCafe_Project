using UnityEngine;

public partial class CafeModel
{
    public void AddExp(int amount)
    {
        if (amount <= 0)
            return;

        mExp.Value += amount;
        GameInstance.Model.Business.RecordExp(amount);
        RefreshStage();
    }

    public void Restore(int exp)
    {
        mExp.Value = Mathf.Max(0, exp);
        RefreshStage();
    }

    // 옛 세이브(레벨 1~50)를 단계로 바꾼다: 1~9 = 1단계, 10~19 = 2단계, 20 이상 = 3단계.
    public void RestoreFromLegacyLevel(int level)
    {
        int stage = level >= 20 ? 3 : level >= 10 ? 2 : 1;
        Restore(GetStageRow(stage)?.NeedExp ?? 0);
    }

    private void RefreshStage()
    {
        int stage = 1;
        foreach (var row in GetStages())
        {
            if (mExp.Value >= row.NeedExp)
                stage = Mathf.Max(stage, row.Tid);
        }
        mStage.Value = stage;
    }
}
