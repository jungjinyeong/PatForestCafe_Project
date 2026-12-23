using UnityEngine;

// 특별층(생산 공방) 가공 기계 — eFurnitureType.ProcessingMachine. 어느 가공 시설인지는 IngredientFacility.csv의 MachineTids에
// 이 가구 Tid가 들어 있는 행으로 정한다(프리팹에 시설 번호를 따로 넣지 않음). 클릭 판정은 InputManager가 한다.
// 누르면 가공섬에서 그 시설 건물을 누를 때와 같은 규칙으로 재료를 얻고, 결과는 로비 알림으로 보여 준다.
// (MachineTids가 있는 시설의 가공섬 건물은 그림만 남고 누르는 기능은 꺼진다.)
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_ProcessingMachine : MonoBehaviour
{
    private PlaceableObject mPlaceable;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    public void Operate()
    {
        if (mPlaceable == null)
            return;

        var facility = FindFacility(mPlaceable.FurnitureTid);
        if (facility == null)
        {
            Logger.Warning($"[Intaraction_ProcessingMachine] 가구 {mPlaceable.FurnitureTid}를 MachineTids에 가진 가공 시설이 없습니다.");
            return;
        }

        int gainedTid = GameInstance.Model.Ingredient.GatherFromFacility(facility.Tid);
        if (gainedTid == 0)
            return;

        var ingredient = GameInstance.Model.Ingredient.Get(gainedTid);
        GameInstance.Model.Notice.Push(eNoticeType.Business,
            Localize.Format("Island_Gathered", facility.Name, ingredient?.Name, ingredient?.Count.Value ?? 0));
    }

    // 가구 Tid → 그 가구를 기계로 쓰는 가공 시설 행. 없으면 null.
    public static CTable.IngredientFacilityRow FindFacility(int furnitureTid)
    {
        var table = GameInstance.Table?.GetTable<CTable.IngredientFacilityRow>();
        if (table == null)
            return null;

        foreach (var row in table.All.Values)
        {
            if (row.MachineTids != null && row.MachineTids.Contains(furnitureTid))
                return row;
        }
        return null;
    }

    // 가공섬 건물을 누를 수 있는지 — 특별층 기계로 옮긴 시설(MachineTids가 있음)은 섬에서 누를 수 없다.
    public static bool IsMovedToSpecialFloor(int facilityTid)
    {
        var row = GameInstance.Table?.Get<CTable.IngredientFacilityRow>(facilityTid);
        return row != null && row.MachineTids != null && row.MachineTids.Count > 0;
    }
}
