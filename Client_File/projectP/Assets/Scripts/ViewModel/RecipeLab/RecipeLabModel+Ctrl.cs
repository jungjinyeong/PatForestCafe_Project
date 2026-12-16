using System.Collections.Generic;

public partial class RecipeLabModel
{
    public int Count => mSequence.Count;
    public bool IsEmpty => mSequence.Count == 0;
    public bool IsFull => mSequence.Count >= MAX_INPUT_COUNT;

    // 첫 재료를 넣은 뒤에는 온도를 바꿀 수 없다(초기화만 가능).
    public bool IsTempLocked => mSequence.Count > 0;

    public bool HasWhippedCream => mSequence.Contains(WHIPPED_CREAM_TID);

    public int LastTid => mSequence.Count > 0 ? mSequence[mSequence.Count - 1] : 0;

    public bool TrySetTemp(CTable.eDrinkTempType temp)
    {
        if (IsTempLocked)
            return false;

        Temp = temp;
        return true;
    }

    public bool TryAdd(int ingredientTid)
    {
        if (ingredientTid == 0 || IsFull)
            return false;

        mSequence.Add(ingredientTid);
        return true;
    }

    // 전체 초기화 — 빈 HOT으로 돌아간다.
    public void Reset()
    {
        mSequence.Clear();
        Temp = CTable.eDrinkTempType.Hot;
    }

    public int CountOf(int ingredientTid)
    {
        int count = 0;
        foreach (int tid in mSequence)
        {
            if (tid == ingredientTid) count++;
        }
        return count;
    }

    // 처음 넣은 순서대로 중복을 뺀 재료 목록(노트 줄 순서).
    public List<int> GetDistinctInOrder()
    {
        var result = new List<int>();
        foreach (int tid in mSequence)
        {
            if (!result.Contains(tid)) result.Add(tid);
        }
        return result;
    }

    public Dictionary<int, int> GetCounts()
    {
        return DrinkCraftHelper.CountIngredients(mSequence);
    }

    // 온도 + 재료별 수량으로 판정(투입 순서 무관). 소모/등록은 하지 않는다.
    public eRecipeLabOutcome Evaluate(out int drinkTid)
    {
        drinkTid = 0;
        if (IsEmpty)
            return eRecipeLabOutcome.None;

        if (!GameInstance.Model.Drink.TryGetRecipeMatch(GetCounts(), Temp, out drinkTid))
            return eRecipeLabOutcome.NotFound;

        return GameInstance.Model.RecipeBook.IsDiscovered(drinkTid)
            ? eRecipeLabOutcome.AlreadyKnown
            : eRecipeLabOutcome.Discovered;
    }
}
