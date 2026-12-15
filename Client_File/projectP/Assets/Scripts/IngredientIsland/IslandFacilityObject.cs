using UnityEngine;

// 가공섬 계절 프리팹의 건물 1개. 클릭 판정은 같은 오브젝트의 Collider2D로 IngredientIslandWorld가 한다.
// 값은 IslandSeasonPrefabBuilder가 건물 이름 → 시설 매칭표로 채운다.
public class IslandFacilityObject : MonoBehaviour
{
    [Tooltip("IngredientFacility.csv Tid. 0이면 재료 시설이 아님")]
    [SerializeField] private int mFacilityTid;
    [Tooltip("누르면 레시피 연구소 팝업을 연다")]
    [SerializeField] private bool mIsRecipeLab;

    public int FacilityTid => mFacilityTid;
    public bool IsRecipeLab => mIsRecipeLab;

#if UNITY_EDITOR
    public void EditorSetup(int facilityTid, bool isRecipeLab)
    {
        mFacilityTid = facilityTid;
        mIsRecipeLab = isRecipeLab;
    }
#endif
}
