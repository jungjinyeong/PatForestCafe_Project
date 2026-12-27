using UniRx;
using UnityEngine;

// 직원이 일하는 자리. 그 자리에 배정된 직원이 있으면 모습(프리팹 Staff/{Look})을 세우고, 바뀌면 갈아 끼운다.
public class StaffSpot : MonoBehaviour
{
    private const string ADDRESS_PREFIX = "Staff/";
    // 맡은 동물이 이만큼 움직여야 다시 따라간다. 조금 움직일 때마다 따라가면 발을 계속 구른다.
    private const float FOLLOW_DISTANCE = 0.5f;

    private eStaffPost mPost;
    private FarmSlotView[] mSlots;
    private StaffData mStaff;
    private CharStaff mFigure;
    private FarmSlotView mNextSlot;
    private Vector3 mDestination;

    // slots: 밭·목장이면 맡은 칸들(다음에 수확할 칸 앞으로 걸어간다). 조리실은 비워 둔다.
    public void Init(eStaffPost post, params FarmSlotView[] slots)
    {
        mPost = post;
        mSlots = slots;
        GameInstance.Model.Staff.Changed.StartWith(Unit.Default).Subscribe(_ => Refresh()).AddTo(this);
    }

    private void Update()
    {
        if (mFigure == null || mSlots == null || mSlots.Length == 0)
            return;

        var next = FindNextSlot();
        var position = next != null ? next.GetWorkPosition(mFigure.transform.position) : transform.position;
        if (next != mNextSlot || Vector3.Distance(mDestination, position) > FOLLOW_DISTANCE)
        {
            mNextSlot = next;
            mDestination = position;
        }
        mFigure.WalkTo(mDestination);
    }

    private void Refresh()
    {
        var staff = GameInstance.Model.Staff.GetWorker(mPost);
        if (staff == mStaff)
            return;

        mStaff = staff;
        if (mFigure != null)
            Destroy(mFigure.gameObject);
        mFigure = null;
        if (staff == null)
            return;

        var prefab = GameInstance.Resource.LoadSync<GameObject>(ADDRESS_PREFIX + staff.Row.Look);
        if (prefab == null)
            return;
        mFigure = Instantiate(prefab, transform.position, Quaternion.identity, transform).GetComponent<CharStaff>();
        mFigure.SetStaff(staff);
        mNextSlot = null;
        mDestination = transform.position;
    }

    // 맡은 칸 중 가장 먼저 다 자랄 칸. 자라는 칸이 없으면 null이고 제자리로 돌아간다.
    private FarmSlotView FindNextSlot()
    {
        FarmSlotView next = null;
        foreach (var slot in mSlots)
        {
            if (slot.Slot == null || !slot.Slot.IsUnlocked.Value || slot.Slot.State.Value != eFarmSlotState.Growing)
                continue;
            if (next == null || slot.Slot.SecondsLeft < next.Slot.SecondsLeft)
                next = slot;
        }
        return next;
    }
}
