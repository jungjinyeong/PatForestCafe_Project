using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;

public partial class BreadModel
{
    #region 종류

    public bool IsMix(int breadTid) => mMixes.ContainsKey(breadTid);

    // 추가 재료를 뺀 원래 빵. 표의 빵과 음료는 그대로 돌려준다.
    public int GetBaseTid(int breadTid) => mMixes.TryGetValue(breadTid, out var mix) ? mix.BaseTid : breadTid;

    // 원래 빵의 표 행. 모르는 번호면 null.
    public DessertRow GetRow(int breadTid) => breadTid != 0 ? GameInstance.Table.Get<DessertRow>(GetBaseTid(breadTid)) : null;

    public IReadOnlyList<int> GetExtras(int breadTid) => mMixes.TryGetValue(breadTid, out var mix) ? mix.Extras : (IReadOnlyList<int>)Array.Empty<int>();

    // 이 빵에 이 재료들을 넣은 빵의 번호. 처음 만드는 조합이면 새로 등록한다. 재료가 없으면 원래 빵이다.
    public int GetOrCreate(int baseTid, IEnumerable<int> extras)
    {
        var sorted = SortExtras(extras);
        int tid = Find(baseTid, sorted);
        if (tid != 0)
            return tid;

        tid = mMixes.Count > 0 ? mMixes.Keys.Max() + 1 : FIRST_MIX_TID;
        Register(new BreadMix { Tid = tid, BaseTid = baseTid, Extras = sorted });
        return tid;
    }

    // 이미 만든 적이 있는 조합의 번호. 없으면 0.
    public int Find(int baseTid, IEnumerable<int> extras)
    {
        var sorted = SortExtras(extras);
        return sorted.Count == 0 ? baseTid
            : mMixes.Values.FirstOrDefault(m => m.BaseTid == baseTid && m.Extras.SequenceEqual(sorted))?.Tid ?? 0;
    }

    private void Register(BreadMix mix)
    {
        mMixes[mix.Tid] = mix;
        GameInstance.Model.Storage.AddBread(mix.Tid, mix.BaseTid);
    }

    // 고른 순서와 관계없이 같은 조합이 같은 이름이 되도록 목록 순서로 맞춘다.
    public static List<int> SortExtras(IEnumerable<int> extras) => extras.Distinct()
        .OrderBy(tid => GameInstance.Table.Get<DessertExtraRow>(tid)?.SortOrder ?? int.MaxValue).ThenBy(tid => tid).ToList();

    #endregion

    #region 재료·가격·특성

    // 이 빵에 넣을 수 있는 추가 재료. 원래 들어가는 가공품은 뺀다.
    public static List<DessertExtraRow> GetUsableExtras(DessertRow bread) => GameInstance.Table.GetTable<DessertExtraRow>().All.Values
        .Where(e => e.Tid != bread.ProcessedTid).OrderBy(e => e.SortOrder).ToList();

    public static int GetExtraValue(int ingredientTid) => GameInstance.Table.Get<DessertExtraRow>(ingredientTid)?.Value ?? 0;

    // 빵 1개에 드는 재료(Tid → 수): 가공품과 추가 재료 하나씩.
    public static Dictionary<int, int> GetNeeds(DessertRow bread, IEnumerable<int> extras)
    {
        var needs = new Dictionary<int, int> { { bread.ProcessedTid, Math.Max(1, bread.ProcessedCount) } };
        foreach (int tid in extras)
        {
            needs.TryGetValue(tid, out int count);
            needs[tid] = count + 1;
        }
        return needs;
    }

    // 지금 창고의 재료로 만들 수 있는 수.
    public static int GetMakeableCount(DessertRow bread, IEnumerable<int> extras) =>
        GetNeeds(bread, extras).Min(n => GameInstance.Model.Storage.GetCount(n.Key) / n.Value);

    // 메뉴 가격 + 넣은 재료의 가치. 계절 배율은 BusinessModel이 곱한다.
    public static int GetPrice(int baseTid, IEnumerable<int> extras) =>
        (int)(GameInstance.Table.Get<MenuItemRow>(baseTid)?.Price ?? 0) + extras.Sum(GetExtraValue);

    public int GetPrice(int breadTid) => GetPrice(GetBaseTid(breadTid), GetExtras(breadTid));

    // 가공품과 추가 재료의 특성을 합친 것. 지금은 보여 주기만 하고 판매에는 영향이 없다.
    public static string GetTagText(DessertRow bread, IEnumerable<int> extras) => LocalizeTag.JoinTags(
        extras.Prepend(bread.ProcessedTid).SelectMany(tid => GameInstance.Table.Get<IngredientRow>(tid).GetTags()).Distinct());

    // "소금빵" / "소금빵 + 치즈" / "소금빵 + 치즈 외 2"
    public static string GetName(int baseTid, IReadOnlyList<int> extras)
    {
        string baseName = GameInstance.Table.Get<MenuItemRow>(baseTid)?.Name ?? baseTid.ToString();
        return extras.Count == 0 ? baseName : Localize.Format("Bread_MixName", baseName, GetExtraText(extras, 1));
    }

    // "치즈, 꿀" / "치즈, 꿀 외 2". 앞에서 maxNames개까지만 이름을 적는다.
    public static string GetExtraText(IReadOnlyList<int> extras, int maxNames = int.MaxValue)
    {
        string names = string.Join(", ", extras.Take(maxNames).Select(GameInstance.Model.Storage.GetName));
        return extras.Count > maxNames ? Localize.Format("Storage_UseMore", names, extras.Count - maxNames) : names;
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data) =>
        data.BreadMixes.AddRange(mMixes.Values.Select(m => new BreadMixSaveEntry { Tid = m.Tid, BaseTid = m.BaseTid, Extras = m.Extras.ToList() }));

    // 창고·진열대·오븐이 이 번호를 쓰므로 그보다 먼저 읽는다. 원래 빵이 표에서 빠졌으면 버린다.
    public void ReadSave(SaveData data)
    {
        foreach (var entry in data.BreadMixes)
        {
            if (entry.Tid >= FIRST_MIX_TID && GameInstance.Table.Get<DessertRow>(entry.BaseTid) != null)
                Register(new BreadMix { Tid = entry.Tid, BaseTid = entry.BaseTid, Extras = SortExtras(entry.Extras) });
        }
    }

    #endregion
}
