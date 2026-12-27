using System;
using System.Collections.Generic;
using UnityEngine;

// 밭·목장 칸에 그려지는 작물·나무·동물 그림. 재료 Tid마다 자라는 단계 그림 3장(0%, 48%, 100%)을 넣는다.
// 동물처럼 단계가 없으면 한 장만 넣어도 된다.
[CreateAssetMenu(fileName = "CropVisualTable", menuName = "World/Crop Visual Table")]
public class CropVisualTable : ScriptableObject
{
    // 둘째 그림으로 바뀌는 진행률(기획서 화면 명세 FARM-02).
    private const float MIDDLE_RATIO = 0.48f;

    [Serializable]
    public class Entry
    {
        public int IngredientTid;
        public Sprite[] Stages;
        [Tooltip("칸 둘레를 돌아다니는 속도(초당 유닛). 0이면 제자리에 있다.")]
        public float WanderSpeed;
    }

    [SerializeField] private List<Entry> mEntries = new List<Entry>();
    [Tooltip("아무것도 심지 않은 밭.")]
    [SerializeField] private Sprite mEmptySprite;
    [Tooltip("다음에 열 칸에 세우는 팻말.")]
    [SerializeField] private Sprite mLockedSprite;

    public Sprite EmptySprite => mEmptySprite;
    public Sprite LockedSprite => mLockedSprite;

    public Sprite GetSprite(int ingredientTid, float ratio)
    {
        var stages = FindEntry(ingredientTid)?.Stages;
        if (stages == null || stages.Length == 0)
            return mEmptySprite;

        int index = ratio >= 1f ? 2 : ratio >= MIDDLE_RATIO ? 1 : 0;
        return stages[Mathf.Min(index, stages.Length - 1)];
    }

    public float GetWanderSpeed(int ingredientTid) => FindEntry(ingredientTid)?.WanderSpeed ?? 0f;

    // 칸마다 매 프레임 불리므로 람다(Find)를 쓰지 않는다.
    private Entry FindEntry(int ingredientTid)
    {
        foreach (var entry in mEntries)
        {
            if (entry.IngredientTid == ingredientTid)
                return entry;
        }
        return null;
    }

#if UNITY_EDITOR
    public void SetEntries(List<Entry> entries, Sprite emptySprite, Sprite lockedSprite)
    {
        mEntries = entries;
        mEmptySprite = emptySprite;
        mLockedSprite = lockedSprite;
    }
#endif
}
