using System.Collections.Generic;

public class IngredientModel : IModelBase
{
    private readonly Dictionary<int, IngredientData> mDicIngredients = new();

    public void Init()
    {
        var drinkIngredientGroup = GameInstance.Table.GetTable<CTable.DrinkIngredientRow>();
        if (drinkIngredientGroup == null)
            Logger.Warning("[IngredientModel] DrinkIngredientGroup을 찾을 수 없습니다.");
        else
            foreach (var row in drinkIngredientGroup.All.Values)
                mDicIngredients[row.Tid] = IngredientData.Create(row.Tid, row.Name);

        var dessertIngredientGroup = GameInstance.Table.GetTable<CTable.DessertIngredientRow>();
        if (dessertIngredientGroup == null)
            Logger.Warning("[IngredientModel] DessertIngredientGroup을 찾을 수 없습니다.");
        else
            foreach (var row in dessertIngredientGroup.All.Values)
                mDicIngredients[row.Tid] = IngredientData.Create(row.Tid, row.Name);
    }

    public IngredientData Get(int tid)
    {
        return mDicIngredients.TryGetValue(tid, out var ingredient) ? ingredient : null;
    }

    public IEnumerable<IngredientData> GetAll() => mDicIngredients.Values;

    public void Gather(int tid, int amount = 1)
    {
        Get(tid)?.Add(amount);
    }

    // 가공섬 시설(IngredientFacility.csv) 탭 시 생산 재료 중 하나를 무작위로 amount개 얻는다(임시 규칙).
    // 얻은 재료 Tid를 반환하고, 시설/재료가 없으면 0.
    public int GatherFromFacility(int facilityTid, int amount = 1)
    {
        var facility = GameInstance.Table.Get<CTable.IngredientFacilityRow>(facilityTid);
        if (facility == null || facility.Ingredients == null)
            return 0;

        var candidates = new List<int>();
        foreach (var tid in facility.Ingredients)
            if (mDicIngredients.ContainsKey(tid))
                candidates.Add(tid);

        if (candidates.Count == 0)
        {
            Logger.Warning($"[IngredientModel] 시설 {facilityTid}에 획득 가능한 재료가 없습니다.");
            return 0;
        }

        int pickedTid = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        Gather(pickedTid, amount);
        return pickedTid;
    }

    public bool HasEnough(int tid, int amount)
    {
        var ingredient = Get(tid);
        return ingredient != null && ingredient.Count.Value >= amount;
    }

    public void Consume(int tid, int amount)
    {
        Get(tid)?.Consume(amount);
    }

    public void SetByTid(int tid, int amount)
    {
        Get(tid)?.Set(amount);
    }

    public void Dispose()
    {
        foreach (var ingredient in mDicIngredients.Values)
            ingredient.Dispose();
        mDicIngredients.Clear();
    }
}
