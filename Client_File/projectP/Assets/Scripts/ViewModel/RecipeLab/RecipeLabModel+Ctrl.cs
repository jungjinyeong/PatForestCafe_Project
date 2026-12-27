using System.Collections.Generic;
using System.Linq;
using CTable;

public partial class RecipeLabModel
{
    public bool IsEmpty => mSequence.Count == 0;

    // 만들 때 실제로 줄어드는 재료 수(물 같은 무한 재료 제외).
    public int CostCount => GetConsumables().Count;

    public void SetTemp(eDrinkTempType temp) => Temp = temp;

    public void Clear() => mSequence.Clear();

    public int CountOf(int ingredientTid) => mSequence.Count(tid => tid == ingredientTid);

    // 연구 화면의 좁은 칸에 쓰는 재료 이름. 긴 이름만 LocalizeCommon.csv에 RecipeLab_Short_{Tid}로 짧게 적어 둔다.
    public static string GetShortName(IngredientRow row)
    {
        string key = "RecipeLab_Short_" + row.Tid;
        return Localize.HasKey(key) ? Localize.Get(key) : row.Name;
    }

    // 누를 때마다 1개 → 2개 → 빼기.
    public eRecipeLabInput Tap(int ingredientTid)
    {
        int count = CountOf(ingredientTid);
        bool hasLeft = GameInstance.Model.Storage.HasEnough(ingredientTid, count + 1);
        if (count < MAX_SAME_COUNT && hasLeft && mSequence.Count < MAX_INPUT_COUNT)
        {
            mSequence.Add(ingredientTid);
            return eRecipeLabInput.Added;
        }
        if (count == 0)
            return hasLeft ? eRecipeLabInput.Full : eRecipeLabInput.NoStock;

        mSequence.RemoveAll(tid => tid == ingredientTid);
        return eRecipeLabInput.Removed;
    }

    // drinkTid는 이미 아는 음료일 때만 채운다. 아직 모르는 음료와 맞아도 미리 알려 주지 않는다.
    public eRecipeLabNote GetNote(out int drinkTid)
    {
        drinkTid = 0;
        if (IsEmpty)
            return eRecipeLabNote.Empty;

        var counts = GetCounts();
        if (GameInstance.Model.Drink.TryGetRecipeMatch(counts, Temp, out int matchTid))
        {
            if (!GameInstance.Model.RecipeBook.IsDiscovered(matchTid))
                return eRecipeLabNote.New;
            drinkTid = matchTid;
            return eRecipeLabNote.Known;
        }
        return GameInstance.Model.RecipeBook.IsFailedCombo(DrinkModel.BuildSignature(counts, Temp)) ? eRecipeLabNote.Tried : eRecipeLabNote.New;
    }

    // 연구권 1장과 담은 재료를 쓴다. 연구권이나 재료가 모자라거나 아는 음료면 아무것도 쓰지 않고 null.
    public RecipeLabResult Make()
    {
        var note = GetNote(out _);
        if (note == eRecipeLabNote.Empty || note == eRecipeLabNote.Known || GameInstance.Model.Item.Ticket < 1)
            return null;

        var consumables = GetConsumables();
        if (!GameInstance.Model.Storage.TryConsume(consumables.GroupBy(tid => tid).ToDictionary(g => g.Key, g => g.Count())))
            return null;
        GameInstance.Model.Item.Consume(ItemModel.TICKET_TID, 1);

        var counts = GetCounts();
        var result = new RecipeLabResult();
        if (GameInstance.Model.Drink.TryGetRecipeMatch(counts, Temp, out int drinkTid))
        {
            result.DrinkTid = drinkTid;
            GameInstance.Model.RecipeBook.Discover(drinkTid);
        }
        else
        {
            GameInstance.Model.RecipeBook.AddFailedCombo(DrinkModel.BuildSignature(counts, Temp));
            result.Hint = FindHint(counts);
            // 쓴 재료의 절반(소수점 버림)은 돌려받는다.
            foreach (int tid in consumables.Take(consumables.Count / 2))
            {
                GameInstance.Model.Storage.Return(tid, 1);
                result.ReturnedTids.Add(tid);
            }
        }
        GameInstance.Save.RequestSave();
        return result;
    }

    private Dictionary<int, int> GetCounts() => mSequence.GroupBy(tid => tid).ToDictionary(g => g.Key, g => g.Count());

    private List<int> GetConsumables() => mSequence.Where(tid => GameInstance.Table.Get<IngredientRow>(tid)?.IsInfinite == false).ToList();

    // 아직 모르는 음료 가운데 가장 가까운 것을 찾아 한 가지만 알려 준다. "이 재료는 맞아요"는 책장의 그 음료에도 남는다.
    private string FindHint(Dictionary<int, int> counts)
    {
        var drink = GameInstance.Model.Drink;
        var book = GameInstance.Model.RecipeBook;

        var otherTemp = Temp == eDrinkTempType.Ice ? eDrinkTempType.Hot : eDrinkTempType.Ice;
        if (drink.TryGetRecipeMatch(counts, otherTemp, out int otherTid) && !book.IsDiscovered(otherTid))
            return Localize.Get("RecipeLab_HintTemp");

        var near = drink.GetAll().Where(d => !book.IsDiscovered(d.Row.Tid))
            .Select(d => (tid: d.Row.Tid, kinds: drink.GetBaseIngredientTids(d.Row.Tid).Distinct().ToList(), isSameTemp: d.Row.DrinkTempType == Temp))
            .Select(d => (d.tid, d.kinds, d.isSameTemp, hits: d.kinds.Where(counts.ContainsKey).ToList()))
            .Where(d => d.hits.Count > 0)
            .OrderByDescending(d => d.hits.Count)
            .ThenBy(d => d.kinds.Count + counts.Count - 2 * d.hits.Count)
            .ThenByDescending(d => d.isSameTemp)
            .FirstOrDefault();
        if (near.hits == null)
            return Localize.Get("RecipeLab_HintNone");

        // 종류는 모두 맞으므로 넣은 수만 다르다.
        if (near.hits.Count == near.kinds.Count && near.hits.Count == counts.Count)
            return Localize.Get("RecipeLab_HintAmount");

        // 이미 알려 준 재료뿐이면 첫 재료를 다시 알려 준다.
        int hintTid = near.hits.FirstOrDefault(tid => book.AddHint(near.tid, tid));
        return Localize.Format("RecipeLab_Hint", GameInstance.Model.Storage.GetName(hintTid != 0 ? hintTid : near.hits[0]));
    }
}
