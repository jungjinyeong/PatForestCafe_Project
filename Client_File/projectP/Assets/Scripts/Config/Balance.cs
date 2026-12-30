using System.Collections.Generic;
using CTable;

// Balance.csv 값을 읽는 곳(플레이하면서 조정하는 초기값). 키 이름 = Balance.csv Key.
// 표에 없는 키는 여기 적힌 기본값(기획서 v5)을 쓴다. 생산 쪽 시간(밭·목장·조리실·오븐·돌보기·보너스)은
// ProductionTimeRate가 곱해진 값으로 돌려준다 — 부르는 쪽에서 다시 곱하지 않는다.
public static class Balance
{
    private static readonly Dictionary<string, float> mValues = new Dictionary<string, float>();
    private static object mSource;

    public static float ProductionTimeRate => UnityEngine.Mathf.Max(0.01f, Get("ProductionTimeRate", 1f));

    public static float CareSpeed => Get("CareSpeed", 2f);
    public static float CareTime => Get("CareTime", 60f) * ProductionTimeRate;
    public static float CareCooldown => Get("CareCooldown", 300f) * ProductionTimeRate;

    public static float ProcessTime => Get("ProcessTime", 45f) * ProductionTimeRate;
    public static float BonusCooldown => Get("BonusCooldown", 300f) * ProductionTimeRate;
    public static int TargetDefault => GetInt("TargetDefault", 40);
    public static int TargetStep => GetInt("TargetStep", 10);
    public static int RawReserve => GetInt("RawReserve", 16);

    public static float CounterTime => Get("CounterTime", 2f);
    public static float KioskTime => Get("KioskTime", 4f);
    public static float DrinkTime => Get("DrinkTime", 5f);
    public static float BakeTime => Get("BakeTime", 90f) * ProductionTimeRate;
    public static int BreadPerTray => GetInt("BreadPerTray", 10);
    public static int BreadExtraMax => GetInt("BreadExtraMax", 4);
    public static int DeliveryExtraMax => GetInt("DeliveryExtraMax", 4);
    public static int StorageMax => GetInt("StorageMax", 999);
    public static int StandSlots => GetInt("StandSlots", 6);

    public static float ReviewDelay => Get("ReviewDelay", 10f);
    public static float ReviewTime => Get("ReviewTime", 6f);
    public static float OrderIntervalHours => Get("OrderIntervalHours", 2f);
    public static int OrderMax => GetInt("OrderMax", 3);
    public static int CupMax => GetInt("CupMax", 3);
    public static float DeliveryRewardRate => Get("DeliveryRewardRate", 1f);
    public static int StampPerReward => GetInt("StampPerReward", 10);
    public static int StampRewardTicket => GetInt("StampRewardTicket", 1);

    public static int BuyBundle => GetInt("BuyBundle", 10);
    public static int ResumeMax => GetInt("ResumeMax", 3);
    public static int AlertMax => GetInt("AlertMax", 5);

    public static float BubbleTime => Get("BubbleTime", 3f);
    public static float LongPress => Get("LongPress", 0.5f);
    public static float MoveTime => Get("MoveTime", 0.4f);
    public static float AutoSaveInterval => Get("AutoSaveInterval", 60f);

    public static float PrepHour => Get("PrepHour", 8f);
    public static int StartGold => GetInt("StartGold", 100000);
    public static int StartTicket => GetInt("StartTicket", 1);
    public static int StartStaff => GetInt("StartStaff", 1);

    public static int ExpPerDrink => GetInt("ExpPerDrink", 1);
    public static int ExpPerBread => GetInt("ExpPerBread", 1);
    public static int ExpPerStar => GetInt("ExpPerStar", 10);

    public static int VendingStock => GetInt("VendingStock", 20);
    public static int VendingPrice => GetInt("VendingPrice", 2000);
    public static int StallPrice => GetInt("StallPrice", 3000);
    public static float TerraceRate => Get("TerraceRate", 0.5f);
    public static float TerraceRepeatRate => Get("TerraceRepeatRate", 0.2f);
    public static float PickupStuckTime => Get("PickupStuckTime", 60f);

    // 작물·차·나무·동물 한 주기(초).
    public static float GetCycle(eCropKind kind)
    {
        switch (kind)
        {
            case eCropKind.Crop: return Get("CropCycle", 30f) * ProductionTimeRate;
            case eCropKind.Tea: return Get("TeaCycle", 60f) * ProductionTimeRate;
            case eCropKind.Tree: return Get("TreeCycle", 90f) * ProductionTimeRate;
            case eCropKind.Animal: return Get("AnimalCycle", 60f) * ProductionTimeRate;
            default: return 0f;
        }
    }

    // 직원 레벨을 곱하기 전의 기본 수확량.
    public static int GetYield(eCropKind kind)
    {
        switch (kind)
        {
            case eCropKind.Crop: return GetInt("CropYield", 1);
            case eCropKind.Tea: return GetInt("TeaYield", 2);
            case eCropKind.Tree: return GetInt("TreeYield", 3);
            case eCropKind.Animal: return GetInt("AnimalYield", 1);
            default: return 0;
        }
    }

    private static int GetInt(string key, int defaultValue) => UnityEngine.Mathf.RoundToInt(Get(key, defaultValue));

    private static float Get(string key, float defaultValue)
    {
        // 언어 변경 등으로 게임을 다시 시작하면 테이블이 새로 만들어지므로 그때 다시 읽는다.
        var table = GameInstance.Table?.GetTable<BalanceRow>();
        if (table == null)
            return defaultValue;

        if (!ReferenceEquals(mSource, table))
        {
            mSource = table;
            mValues.Clear();
            foreach (var row in table.All.Values)
                mValues[row.Key] = row.Value;
        }

        return mValues.TryGetValue(key, out float value) ? value : defaultValue;
    }
}
