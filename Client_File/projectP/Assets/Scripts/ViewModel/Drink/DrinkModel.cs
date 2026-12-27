using System.Collections.Generic;
using System.Linq;
using System.Text;

public class DrinkModel : IModelBase
{
    // 얼음은 커피머신 제작에서 재료 슬롯에 넣지 않고, ICE 음료 제작 시 레시피에 적힌 개수만큼 자동 소모한다.
    public const int ICE_INGREDIENT_TID = 100008;

    private readonly Dictionary<int, DrinkData> mDicDrinks = new();

    // (얼음 제외 재료 조합 서명 "Tid:Count,..." + 온도) → Tid. 재료 조합+온도 하나당 음료 하나를 가정한다.
    // 아이스/핫 음료가 같은 재료를 쓰는 경우(예: 아메리카노)가 있어 온도까지 키에 포함해야 구분된다.
    // 테이블 로드 시 1회만 구축(런타임에 DrinkTable이 바뀌지 않으므로 무효화 불필요).
    private readonly Dictionary<string, int> mRecipeSignatureToTid = new();

    // 음료별 얼음 제외 재료 목록(중복 포함)과 자동 소모할 얼음 개수.
    private readonly Dictionary<int, List<int>> mBaseIngredientTids = new();
    private readonly Dictionary<int, int> mIceCounts = new();
    // 음료별 창고에서 쓰는 재료(무한 재료 제외). 레시피는 바뀌지 않으므로 한 번만 만든다. 밖으로는 사본만 준다.
    private readonly Dictionary<int, Dictionary<int, int>> mConsumableCounts = new();

    // 얼음을 뺀 재료가 같은 음료 묶음(아이스/핫 짝). 음료 → 대표 Tid(가장 작은 Tid), 대표 → 온도별 Tid.
    private readonly Dictionary<int, int> mGroupTids = new();
    private readonly Dictionary<int, Dictionary<CTable.eDrinkTempType, int>> mVariants = new();

    public void Init()
    {
        var group = GameInstance.Table.GetTable<CTable.DrinkRow>();
        if (group == null)
        {
            Logger.Warning("[DrinkModel] DrinkGroup을 찾을 수 없습니다.");
            return;
        }

        foreach (var row in group.All.Values)
        {
            mDicDrinks[row.Tid] = DrinkData.Create(row);

            var baseIngredients = new List<int>();
            int iceCount = 0;
            foreach (int ingredientTid in GetIngredientTids(row))
            {
                if (ingredientTid == ICE_INGREDIENT_TID) iceCount++;
                else baseIngredients.Add(ingredientTid);
            }

            mBaseIngredientTids[row.Tid] = baseIngredients;
            mIceCounts[row.Tid] = iceCount;
            mConsumableCounts[row.Tid] = BuildConsumableCounts(baseIngredients, iceCount);

            if (baseIngredients.Count == 0)
                continue;

            string signature = BuildSignature(CountIngredients(baseIngredients), row.DrinkTempType);
            if (mRecipeSignatureToTid.ContainsKey(signature))
                Logger.Warning($"[DrinkModel] 재료 조합+온도가 중복된 DrinkRow가 있습니다. Tid={row.Tid}");
            else
                mRecipeSignatureToTid[signature] = row.Tid;
        }

        BuildGroups();
    }

    private void BuildGroups()
    {
        foreach (var group in mDicDrinks.Keys.GroupBy(tid => string.Join(",", mBaseIngredientTids[tid].OrderBy(t => t))))
        {
            int groupTid = group.Min();
            mVariants[groupTid] = new Dictionary<CTable.eDrinkTempType, int>();
            foreach (int tid in group)
            {
                mGroupTids[tid] = groupTid;
                mVariants[groupTid][mDicDrinks[tid].Row.DrinkTempType] = tid;
            }
        }
    }

    public IEnumerable<DrinkData> GetAll() => mDicDrinks.Values;

    // 아이스/핫 짝을 대표하는 Tid.
    public int GetGroupTid(int drinkTid) => mGroupTids.TryGetValue(drinkTid, out int groupTid) ? groupTid : drinkTid;

    // 같은 음료의 그 온도 행. 그 온도가 없는 음료면 있는 행을 돌려준다.
    public int GetVariant(int drinkTid, CTable.eDrinkTempType temp)
    {
        if (!mVariants.TryGetValue(GetGroupTid(drinkTid), out var variants))
            return drinkTid;
        return variants.TryGetValue(temp, out int tid) ? tid : variants.Values.First();
    }

    // 온도를 뺀 이름("아이스 아메리카노" → "아메리카노"). 앞말은 LocalizeCommon Drink_PrefixIce/Hot.
    public string GetBaseName(int drinkTid)
    {
        string name = GetName(drinkTid);
        foreach (string key in new[] { "Drink_PrefixIce", "Drink_PrefixHot" })
        {
            string prefix = Localize.Get(key);
            if (!string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase) && name.Length > prefix.Length)
                return name.Substring(prefix.Length).TrimStart();
        }
        return name;
    }

    // 배운 음료 중 재료가 모자라 지금 팔 수 없는 것.
    public List<int> GetSoldOutDrinks() => GameInstance.Model.RecipeBook.GetDiscoveredTids().Where(tid => Get(tid) != null && !CanMake(tid)).ToList();

    // 배운 음료 중 하나라도 만들 수 있는지.
    public bool CanMakeAny()
    {
        foreach (int tid in GameInstance.Model.RecipeBook.GetDiscoveredTids())
        {
            if (CanMake(tid))
                return true;
        }
        return false;
    }

    // 배운 음료 중 지금 팔 수 없는 것이 하나라도 있는지.
    public bool HasSoldOut()
    {
        foreach (int tid in GameInstance.Model.RecipeBook.GetDiscoveredTids())
        {
            if (Get(tid) != null && !CanMake(tid))
                return true;
        }
        return false;
    }

    public DrinkData Get(int tableId)
    {
        return mDicDrinks.TryGetValue(tableId, out var drink) ? drink : null;
    }

    public UnityEngine.Sprite GetIcon(int drinkTid)
    {
        var row = Get(drinkTid)?.MenuItemRow;
        return row != null ? Extension.ExtensionUI.GetAtlasSprite(row.Atlas, row.Icon) : null;
    }

    public string GetName(int drinkTid)
    {
        return Get(drinkTid)?.MenuItemRow?.Name ?? drinkTid.ToString();
    }

    // 얼음을 제외한 재료 조합(Tid→개수)과 온도가 정확히 일치하는 DrinkRow의 Tid를 찾는다.
    // O(M log M)(M = 선택한 재료 종류 수, ≤5) — 사전 구축된 mRecipeSignatureToTid 덕분에 DrinkRow 개수와 무관하다.
    public bool TryGetRecipeMatch(IReadOnlyDictionary<int, int> baseIngredientCounts, CTable.eDrinkTempType temp, out int drinkTid)
    {
        drinkTid = 0;
        if (baseIngredientCounts == null || baseIngredientCounts.Count == 0)
            return false;

        return mRecipeSignatureToTid.TryGetValue(BuildSignature(baseIngredientCounts, temp), out drinkTid);
    }

    public IReadOnlyList<int> GetBaseIngredientTids(int drinkTid)
    {
        return mBaseIngredientTids.TryGetValue(drinkTid, out var list) ? list : (IReadOnlyList<int>)System.Array.Empty<int>();
    }

    public int GetIceCount(int drinkTid)
    {
        return mIceCounts.TryGetValue(drinkTid, out int count) ? count : 0;
    }

    // 손님 주문용: 무한 재료(IngredientRow.IsInfinite — 물·얼음)를 뺀 재료가 창고에 모두 있으면 제작 가능.
    public bool CanMake(int drinkTid)
    {
        if (!mConsumableCounts.TryGetValue(drinkTid, out var counts))
            return false;

        foreach (var pair in counts)
        {
            if (!GameInstance.Model.Storage.HasEnough(pair.Key, pair.Value))
                return false;
        }
        return true;
    }

    // 손님이 주문할 때 재료를 한 번 쓴다(무한 재료 제외). 모자라면 아무것도 쓰지 않고 false.
    public bool TryConsumeIngredients(int drinkTid) =>
        mConsumableCounts.TryGetValue(drinkTid, out var counts) && GameInstance.Model.Storage.TryConsume(counts);

    // 이 음료를 만들 때 창고에서 모자란 재료.
    public List<int> GetLackingIngredients(int drinkTid)
    {
        var lacking = new List<int>();
        AddLackingIngredients(drinkTid, lacking);
        return lacking;
    }

    // 모자란 재료를 result 뒤에 붙인다. 자주 도는 계산(알림)에서 목록 하나를 돌려쓰기 위한 것.
    public void AddLackingIngredients(int drinkTid, List<int> result)
    {
        if (!mConsumableCounts.TryGetValue(drinkTid, out var counts))
            return;

        foreach (var pair in counts)
        {
            if (!GameInstance.Model.Storage.HasEnough(pair.Key, pair.Value))
                result.Add(pair.Key);
        }
    }

    // 받은 쪽이 추가 재료를 더해 쓰므로(DeliveryModel) 사본을 준다.
    public Dictionary<int, int> GetConsumableIngredientCounts(int drinkTid) =>
        mConsumableCounts.TryGetValue(drinkTid, out var counts) ? new Dictionary<int, int>(counts) : new Dictionary<int, int>();

    private static Dictionary<int, int> BuildConsumableCounts(List<int> baseIngredientTids, int iceCount)
    {
        var counts = CountIngredients(baseIngredientTids);
        if (iceCount > 0)
            counts[ICE_INGREDIENT_TID] = iceCount;

        var result = new Dictionary<int, int>();
        foreach (var pair in counts)
        {
            var row = GameInstance.Table.Get<CTable.IngredientRow>(pair.Key);
            if (row != null && row.IsInfinite)
                continue;
            result[pair.Key] = pair.Value;
        }
        return result;
    }

    private static IEnumerable<int> GetIngredientTids(CTable.DrinkRow row)
    {
        if (row.DrinkIngredient1 != 0) yield return row.DrinkIngredient1;
        if (row.DrinkIngredient2 != 0) yield return row.DrinkIngredient2;
        if (row.DrinkIngredient3 != 0) yield return row.DrinkIngredient3;
        if (row.DrinkIngredient4 != 0) yield return row.DrinkIngredient4;
        if (row.DrinkIngredient5 != 0) yield return row.DrinkIngredient5;
    }

    private static Dictionary<int, int> CountIngredients(IEnumerable<int> ingredientTids)
    {
        var counts = new Dictionary<int, int>();
        foreach (int tid in ingredientTids)
        {
            counts.TryGetValue(tid, out int count);
            counts[tid] = count + 1;
        }
        return counts;
    }

    // 선택 순서와 무관하게 같은 조합이면 같은 문자열이 나오도록 Tid 오름차순으로 정규화한다.
    public static string BuildSignature(IReadOnlyDictionary<int, int> ingredientCounts, CTable.eDrinkTempType temp)
    {
        var sb = new StringBuilder();
        foreach (var tid in ingredientCounts.Keys.OrderBy(t => t))
        {
            if (sb.Length > 0) sb.Append(',');
            sb.Append(tid).Append(':').Append(ingredientCounts[tid]);
        }
        sb.Append('/').Append(temp);
        return sb.ToString();
    }

    public void Dispose()
    {
        mDicDrinks.Clear();
        mRecipeSignatureToTid.Clear();
        mBaseIngredientTids.Clear();
        mIceCounts.Clear();
        mConsumableCounts.Clear();
        mGroupTids.Clear();
        mVariants.Clear();
    }
}
