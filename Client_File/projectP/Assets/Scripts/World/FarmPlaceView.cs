using System.Collections.Generic;
using CTable;
using UnityEngine;

// 밭·목장 화면(World_Farm, World_Ranch)의 루트. 칸 여섯 개와 두 칸마다 한 명씩 일하는 직원 자리를 준비한다.
public class FarmPlaceView : MonoBehaviour
{
    private static readonly List<FarmPlaceView> mActive = new List<FarmPlaceView>();

    [SerializeField] private eIngredientPlace mPlace = eIngredientPlace.Farm;
    [Tooltip("1번 칸부터 순서대로.")]
    [SerializeField] private FarmSlotView[] mSlots;
    [Tooltip("1,2번 / 3,4번 / 5,6번을 맡는 직원 자리.")]
    [SerializeField] private StaffSpot[] mStaffSpots;

    // 씬에 켜져 있는 밭과 목장.
    public static IReadOnlyList<FarmPlaceView> Active => mActive;
    public eIngredientPlace Place => mPlace;

    private void OnEnable() => mActive.Add(this);
    private void OnDisable() => mActive.Remove(this);

    // 칸에 심은 그림의 영역(월드 좌표).
    public Bounds GetSlotBounds(int index) => mSlots[index - 1].TargetBounds;

    // GameInstance.Init()이 끝난 뒤 로비를 여는 단계에서 부른다.
    public void Init()
    {
        foreach (var slot in mSlots)
            slot.Init(mPlace);

        for (int i = 0; i < mStaffSpots.Length; i++)
        {
            int first = i * FarmModel.SLOTS_PER_STAFF;
            mStaffSpots[i].Init(StaffModel.GetFarmPost(mPlace, i + 1), mSlots[first], mSlots[first + 1]);
        }
    }
}
