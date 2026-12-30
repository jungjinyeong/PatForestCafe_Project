using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 시설 커스텀. 스킨 = 같은 종류(FurnitureType) 시설의 테마별 Furniture 행이다. 산 스킨은 같은 종류 시설에 몇 번이든 입힐 수 있고,
// 오븐처럼 여러 대인 시설은 한 대씩 따로 입힌다(PlacementModel이 그 배치의 가구 Tid를 바꾼다).
public class SkinModel : IModelBase
{
    private static readonly eFurnitureType[] SKIN_TYPES =
    {
        eFurnitureType.Counter, eFurnitureType.Oven, eFurnitureType.Stairwell, eFurnitureType.Exit,
        eFurnitureType.Mailbox, eFurnitureType.RecipeLab, eFurnitureType.Kiosk,
    };

    private readonly HashSet<int> mOwnedSkins = new HashSet<int>();

    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init() { }

    // 커스텀 버튼이 있는 시설인지.
    public static bool HasSkin(eFurnitureType type) => SKIN_TYPES.Contains(type);

    // 그 시설에 입힐 수 있는 테마 목록(Tid 순 = 테마 순).
    public static List<FurnitureRow> GetSkins(eFurnitureType type)
    {
        var table = GameInstance.Table?.GetTable<FurnitureRow>();
        return table == null || !HasSkin(type) ? new List<FurnitureRow>()
            : table.All.Values.Where(r => r.FurnitureType == type).OrderBy(r => r.Tid).ToList();
    }

    // 이미 놓여 있거나 가진 적이 있는 테마는 산 것으로 본다.
    public bool IsOwned(int furnitureTid) => mOwnedSkins.Contains(furnitureTid) || GameInstance.Model.Placement.GetOwnedCount(furnitureTid, false) > 0;

    // 없는 테마면 골드를 쓰고 바로 입힌다. 가진 테마는 비용 없이 입힌다.
    public bool TryApply(int placementId, int furnitureTid)
    {
        var record = GameInstance.Model.Placement.GetRecord(placementId);
        var current = record != null ? GameInstance.Table.Get<FurnitureRow>(record.Tid) : null;
        var skin = GameInstance.Table.Get<FurnitureRow>(furnitureTid);
        if (current == null || skin == null || current.FurnitureType != skin.FurnitureType || record.Tid == furnitureTid)
            return false;

        bool isBuying = !IsOwned(furnitureTid);
        if (isBuying && !GameInstance.Model.Item.TrySpendGold(skin.Price))
            return false;

        // 더 큰 테마(ㄷ자 계산대)를 놓을 자리가 없으면 바뀌지 않는다. 낸 골드는 돌려준다.
        if (!GameInstance.Model.Placement.ChangeSkin(placementId, furnitureTid))
        {
            if (isBuying)
                GameInstance.Model.Item.AddGold(skin.Price);
            GameInstance.Model.Alert.ShowToast(Localize.Get("Skin_NoRoom"));
            return false;
        }

        // 바꾼 뒤에는 원래 테마를 가진 수가 0이 될 수 있으므로 둘 다 산 것으로 남긴다.
        mOwnedSkins.Add(current.Tid);
        mOwnedSkins.Add(furnitureTid);

        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    public void WriteSave(SaveData data) => data.OwnedSkins.AddRange(mOwnedSkins);

    public void ReadSave(SaveData data)
    {
        foreach (int tid in data.OwnedSkins)
        {
            if (GameInstance.Table.Get<FurnitureRow>(tid) != null)
                mOwnedSkins.Add(tid);
        }
    }

    public void Dispose()
    {
        mOwnedSkins.Clear();
        mChanged.Dispose();
    }
}
