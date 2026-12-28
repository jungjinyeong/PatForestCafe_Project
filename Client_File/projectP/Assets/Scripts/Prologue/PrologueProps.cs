using System.Collections.Generic;
using CTable;
using UnityEngine;

// 층 기본 배치의 가구를 그림만 있는 소품으로 놓는다. 자리와 그림은 실제 가구 프리팹에서 읽으므로 로비로 넘어갈 때 어긋나지 않는다.
// 배치 모델과 저장, 칸 점유는 건드리지 않는다.
public class PrologueProps
{
    private readonly PrologueRoom mRoom;
    private readonly Transform mParent;
    // 프리팹이 켜지면 게임 기능이 시작되므로, 꺼 둔 이 아래에 만들어 그림만 베낀다.
    private readonly GameObject mHidden;
    private readonly Dictionary<eFurnitureType, Transform> mProps = new Dictionary<eFurnitureType, Transform>();

    public PrologueProps(PrologueRoom room, Transform parent)
    {
        mRoom = room;
        mParent = parent;
        mHidden = new GameObject("Hidden");
        mHidden.SetActive(false);
        mHidden.transform.SetParent(parent, false);
        foreach (var entry in room.Preset.Furniture)
        {
            if (!entry.IsSub)
                Create(entry);
        }
    }

    public Transform Get(eFurnitureType type) => mProps.TryGetValue(type, out var prop) ? prop : null;

    // 가구 본체의 그림(첫 번째 그림).
    public SpriteRenderer GetPicture(eFurnitureType type) => Get(type)?.GetComponentInChildren<SpriteRenderer>(true);

    private void Create(FloorPresetData.FurnitureEntry entry)
    {
        var row = GameInstance.Table.Get<FurnitureRow>(entry.Tid);
        var visual = GameInstance.Model.Placement.GetFurnitureVisual(entry.Tid, false);
        var prefab = GameInstance.Model.Placement.LoadVisualPrefab(visual);
        if (row == null || prefab == null)
            return;

        var source = Object.Instantiate(prefab, mHidden.transform).GetComponent<PlaceableObject>();
        source.SetFurnitureTid(entry.Tid);
        source.SetOrientation(entry.Direction, entry.FlipX);
        source.SetColor(entry.ColorIndex);
        source.transform.position = mRoom.Area.GetFootprintCenterWorld(new Vector3Int(entry.Cell.x, entry.Cell.y, 0), source.Footprint, mRoom.Area.Bounds.center.z);

        var stateSprite = GetFirstDaySprite(source);
        if (stateSprite != null)
            source.Picture.sprite = stateSprite;

        bool isWall = source.Surface == ePlacementSurface.Wall;
        float footY = source.transform.position.y - source.Footprint.y * 0.5f;
        var prop = new GameObject(prefab.name).transform;
        prop.SetParent(mParent, false);
        prop.position = source.transform.position;
        CopyPicture(source.Picture, prop, isWall ? PrologueRoom.ORDER_WALL : mRoom.GetOrder(footY));
        mProps[row.FurnitureType] = prop;
        Object.Destroy(source.gameObject);
    }

    // 새 게임의 로비가 처음 열릴 때의 상태 그림: 영업 전이고, 진열대가 비어 키오스크는 꺼져 있고, 우편함도 비었다.
    private static Sprite GetFirstDaySprite(PlaceableObject source)
    {
        if (source.TryGetComponent(out Intaraction_Kiosk kiosk))
            return kiosk.OffSprite;
        if (source.TryGetComponent(out Intaraction_Mailbox mailbox))
            return mailbox.EmptySprite;
        if (!source.TryGetComponent(out FurnitureBusinessSprite business))
            return null;
        business.Init();
        return business.CurrentSprite;
    }

    // 본체 그림만 베낀다. 계산대 뒤의 나고처럼 프리팹에 딸린 다른 그림은 이야기에 나오지 않는다.
    private static void CopyPicture(SpriteRenderer source, Transform prop, int order)
    {
        var picture = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(prop, false);
        picture.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        picture.transform.localScale = source.transform.lossyScale;
        picture.sharedMaterial = source.sharedMaterial;
        picture.sprite = source.sprite;
        picture.flipX = source.flipX;
        picture.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple)
            picture.size = source.size;
        picture.sortingOrder = order;
    }
}
