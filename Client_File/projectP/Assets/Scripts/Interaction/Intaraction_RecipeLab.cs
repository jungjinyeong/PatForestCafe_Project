using UnityEngine;

// 연구 작업대 — 가진 연구권 수를 말풍선으로 보여 준다. 한 장도 없으면 0이 보인다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_RecipeLab : MonoBehaviour, IPlacedBehaviour
{
    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 2.1f, 0f);

    private WorldBadge mBadge;
    private bool mIsPlaced;

    private void Update()
    {
        if (!mIsPlaced)
            return;

        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        mBadge?.Show(GameIcons.Get("icon_book"), true, eBadgeMark.None, GameInstance.Model.Item.Ticket.ToString());
    }

    public void OnPlaced(int placementId) => mIsPlaced = true;

    public void OnRemoved(int placementId) => mIsPlaced = false;
}
