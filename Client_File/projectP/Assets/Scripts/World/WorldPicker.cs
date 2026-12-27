using System.Collections.Generic;
using UnityEngine;

// 누른 자리에 겹쳐 있는 것들 중 하나를 고른다.
// 받을 것이 있는 대상 → 시설·가구·밭 칸 → 손님·직원 순서이고, 같은 순서면 앞(아래쪽)에 있는 것이다.
public static class WorldPicker
{
    private enum eRank
    {
        Character,
        Facility,
        Claim,
    }

    private static readonly List<Collider2D> mHits = new List<Collider2D>();

    public static IWorldTarget Pick(Vector2 worldPos)
    {
        IWorldTarget best = null;
        foreach (var target in FindAll(worldPos))
        {
            if (best == null || IsBefore(target, best))
                best = target;
        }
        return best;
    }

    private static IEnumerable<IWorldTarget> FindAll(Vector2 worldPos)
    {
        // 밭 칸·손님·직원과 머리 위 말풍선은 콜라이더로 찾는다.
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = LayerMask.GetMask("Character", "Furniture") };
        Physics2D.OverlapPoint(worldPos, filter, mHits);
        foreach (var hit in mHits)
        {
            var target = hit.GetComponentInParent<IWorldTarget>() ?? FurnitureTarget.Create(hit.GetComponentInParent<PlaceableObject>());
            if (target != null)
                yield return target;
        }

        // 가구 콜라이더는 바닥 칸만 덮는다. 키가 큰 그림의 위쪽을 눌러도 되게 그림으로도 찾는다.
        foreach (var placeable in PlaceableObject.FindAllByPicture(worldPos))
        {
            var target = FurnitureTarget.Create(placeable);
            if (target != null)
                yield return target;
        }
    }

    private static bool IsBefore(IWorldTarget target, IWorldTarget other)
    {
        var rank = GetRank(target);
        var otherRank = GetRank(other);
        return rank != otherRank ? rank > otherRank : target.TargetBounds.min.y < other.TargetBounds.min.y;
    }

    private static eRank GetRank(IWorldTarget target) =>
        target.HasClaim ? eRank.Claim : target is CharBase ? eRank.Character : eRank.Facility;
}
