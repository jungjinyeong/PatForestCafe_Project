using UnityEngine;

// 놓인 가구 하나를 누르는 대상으로 감싼 것. 종류마다 다른 카드 내용은 FurnitureCard가 채운다.
public sealed class FurnitureTarget : IWorldTarget
{
    // 카드에서 [만들 것]이나 [목표]를 눌러 펼친 부분.
    public enum eExpand
    {
        None,
        Product,
        TargetStock,
    }

    public PlaceableObject Placeable { get; }
    public int PlacementId => Placeable.PlacementId;
    public CTable.eFurnitureType Type { get; }
    public eExpand Expand { get; set; }

    public Transform TargetTransform => Placeable != null ? Placeable.transform : null;
    public Bounds TargetBounds => Placeable.PictureBounds;
    public string TargetName => FurnitureCard.GetTitle(this);
    public SpriteRenderer TargetRenderer => Placeable != null ? Placeable.Picture : null;

    private KitchenFacilityData Kitchen => Type == CTable.eFurnitureType.ProcessingMachine
        ? GameInstance.Model.Kitchen.GetByFurniture(Placeable.FurnitureTid) : null;

    public bool HasClaim => Kitchen != null && Kitchen.IsBonusPending.Value;

    private FurnitureTarget(PlaceableObject placeable, CTable.eFurnitureType type)
    {
        Placeable = placeable;
        Type = type;
    }

    // 카드가 있는 가구면 만들어 준다. 바닥·벽지·러그처럼 빈 바닥으로 보는 것은 null.
    public static FurnitureTarget Create(PlaceableObject placeable)
    {
        if (placeable == null || placeable.PlacementId < 0 || placeable.IsSubFurniture)
            return null;

        var row = GameInstance.Table.Get<CTable.FurnitureRow>(placeable.FurnitureTid);
        if (row == null)
            return null;

        switch (row.FurnitureType)
        {
            case CTable.eFurnitureType.Tile:
            case CTable.eFurnitureType.Wall:
            case CTable.eFurnitureType.Carpet:
                return null;
            default:
                return new FurnitureTarget(placeable, row.FurnitureType);
        }
    }

    public void SetPressed(bool isPressed)
    {
        if (Placeable != null)
            Placeable.SetPressed(isPressed);
    }

    public bool HandleTap()
    {
        switch (Type)
        {
            case CTable.eFurnitureType.Oven:
                if (GameInstance.Model.Oven.Get(PlacementId)?.State.Value != eOvenState.Empty)
                    return false;
                LobbyNavigator.OpenBreadSelect(PlacementId);
                return true;

            case CTable.eFurnitureType.ProcessingMachine:
                // 보너스는 바로 주고 카드도 이어서 연다.
                if (HasClaim)
                {
                    ClaimBonus();
                    return false;
                }
                if (Kitchen == null || !Kitchen.IsUnlocked.Value || Kitchen.State.Value != eKitchenState.NoStaff)
                    return false;
                LobbyNavigator.OpenStaff(Kitchen.Post);
                return true;

            // 조명·벽난로·커튼은 바로 켜고 끈다. 옮기기는 길게 누르기.
            default:
                return Placeable.TryGetComponent(out Intaraction_Toggle toggle) && toggle.TryToggle();
        }
    }

    public bool BuildCard(WorldCardContent card) => FurnitureCard.Build(this, card);

    public string GetBubbleText() => null;
    public WorldCardButton GetBubbleButton() => null;

    private void ClaimBonus()
    {
        var facility = Kitchen;
        if (GameInstance.Model.Kitchen.ClaimBonus(facility) > 0)
            GameInstance.Sound.PlayUI(eUISound.Get);
        else
            GameInstance.Model.Alert.ShowRefusal(Localize.Format("Card_StorageFull", GameInstance.Model.Storage.GetName(facility.LastTid)));
    }
}
