using System.Linq;
using CTable;
using Extension;
using UniRx;
using UnityEngine;

// 층 이동 패널. 카페 층(T3~B3)과 조리실·밭·목장·마을로 바로 간다.
public class UISideFloorView : UISideView
{
    private static readonly eFloorType[] PLACES = { eFloorType.Kitchen, eFloorType.Farm, eFloorType.Ranch, eFloorType.Village };

    [SerializeField] private UIFloorRow mRowTemplate;
    [Tooltip("조리실, 밭, 목장, 마을 순서.")]
    [SerializeField] private UIPlaceButton[] mPlaceButtons;

    private UITemplateList<UIFloorRow> mRows;

    public override void Init()
    {
        base.Init();
        mRows = new UITemplateList<UIFloorRow>(mRowTemplate);
        for (int i = 0; i < mPlaceButtons.Length; i++)
        {
            var place = PLACES[i];
            mPlaceButtons[i].Init(() => LobbyNavigator.TogglePlace(place));
        }
    }

    // 멈춘 시설이나 칸이 있는 장소 수(층 이동 아이콘의 빨간 숫자).
    public static int GetStoppedPlaceCount() => PLACES.Count(IsStopped);

    protected override void Refresh()
    {
        var model = GameInstance.Model.Floor;
        int viewing = model.ViewingFloor.Value;
        var floors = model.Floors.Where(f => model.IsCafeFloor(f.Tid)).ToList();
        mRows.Show(floors, (row, floor) => row.Set(floor, floor.Tid == viewing, !model.IsUnlocked(floor.Tid), () => OnClickFloor(floor)));

        for (int i = 0; i < mPlaceButtons.Length; i++)
            mPlaceButtons[i].Set(model.GetFloorType(viewing) == PLACES[i], IsStopped(PLACES[i]));
    }

    private static void OnClickFloor(FloorRow floor)
    {
        var model = GameInstance.Model.Floor;
        if (model.IsUnlocked(floor.Tid))
        {
            LobbyNavigator.GoFloor(floor.Tid);
            return;
        }

        string reason = model.GetLockReason(floor.Tid);
        if (string.IsNullOrEmpty(reason))
            LobbyNavigator.OpenFloorShop(floor.Tid);
        else
            GameInstance.Model.Alert.ShowRefusal(reason);
    }

    private static bool IsStopped(eFloorType place)
    {
        // 마을에는 멈출 일이 없다.
        if (place == eFloorType.Village)
            return false;
        if (place == eFloorType.Kitchen)
            return GameInstance.Model.Kitchen.Facilities.Any(f => f.IsUnlocked.Value && (f.State.Value == eKitchenState.NoStaff || f.State.Value == eKitchenState.LackRaw));

        return GameInstance.Model.Farm.GetSlots(place == eFloorType.Farm ? eIngredientPlace.Farm : eIngredientPlace.Ranch)
            .Any(s => s.State.Value == eFarmSlotState.Paused || s.State.Value == eFarmSlotState.Ready);
    }
}
