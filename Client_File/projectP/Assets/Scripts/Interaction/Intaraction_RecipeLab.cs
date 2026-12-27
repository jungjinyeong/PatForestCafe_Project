using UnityEngine;

// 연구 작업대 — 가진 연구권 수를 말풍선으로 보여 준다. 한 장도 없으면 0이 보인다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_RecipeLab : MonoBehaviour, IPlacedBehaviour
{
    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 2.1f, 0f);

    private WorldBadge mBadge;
    private bool mIsPlaced;
    // 글자로 바꿔 둔 연구권 수. 수가 바뀔 때만 다시 만든다.
    private long mTicket = -1;
    private string mTicketText;

    private void Update()
    {
        if (!mIsPlaced)
            return;

        long ticket = GameInstance.Model.Item.Ticket;
        if (mTicket != ticket)
        {
            mTicket = ticket;
            mTicketText = ticket.ToString();
        }

        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        mBadge?.Show(GameIcons.Get("icon_book"), true, eBadgeMark.None, mTicketText);
    }

    public void OnPlaced(int placementId) => mIsPlaced = true;

    public void OnRemoved(int placementId) => mIsPlaced = false;
}
