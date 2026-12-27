using System;
using System.Collections.Generic;
using UnityEngine;

// 가공 시설이 일하는 모습. 만드는 가공품마다 세 단계(붓기 → 젓기 → 담기·누르기)의 그림과 이름을 넣는다.
// 그림 한 장이 시설 전체라서 PlaceableObject가 그림만 갈아 끼우면 색·테두리·뛰는 움직임이 그대로 따라온다.
[CreateAssetMenu(fileName = "KitchenWorkVisual", menuName = "World/Kitchen Work Visual")]
public class KitchenWorkVisual : ScriptableObject
{
    private const float MIN_FRAME_SECONDS = 0.05f;

    [Serializable]
    public class Step
    {
        [Tooltip("가공 진행률이 여기에 닿으면 다음 단계로 넘어간다.")]
        public float EndRatio = 1f;
        [Tooltip("단계 이름의 로컬라이징 키(볼에서 젓기 …).")]
        public string TextKey;
        public float FrameSeconds = 0.15f;
        [Tooltip("차례로 되풀이하는 그림.")]
        public Sprite[] Frames;

        // 게임 시간이 멈춰도 다른 월드 그림처럼 계속 움직인다(WorldMotion과 같은 실제 시간).
        public Sprite CurrentFrame => Frames == null || Frames.Length == 0 ? null
            : Frames[(int)(Time.unscaledTime / Mathf.Max(MIN_FRAME_SECONDS, FrameSeconds)) % Frames.Length];
    }

    [Serializable]
    public class Entry
    {
        public int ProductTid;
        public Step[] Steps;
    }

    [SerializeField] private List<Entry> mEntries = new List<Entry>();

    // 그 가공품을 만드는 지금 단계. 넣어 둔 것이 없으면 null.
    public Step GetStep(int productTid, float ratio)
    {
        var steps = mEntries.Find(e => e.ProductTid == productTid)?.Steps;
        if (steps == null || steps.Length == 0)
            return null;

        foreach (var step in steps)
        {
            if (ratio < step.EndRatio)
                return step;
        }
        return steps[steps.Length - 1];
    }
}
