using System;
using UniRx;
using UnityEngine;

// 둘기 연출을 그리는 판. 둘기와 떨어지는 깃털, 하트, 연기를 만든다. 월드와 화면(커피머신, 리뷰 알림)이 같이 쓴다.
public class DoveStage
{
    private const float FEATHER_SECONDS = 1.6f;
    private const float FEATHER_FALL = 46f;
    private const float FEATHER_SWING = 8f;
    private const float FEATHER_DELAY = 0.18f;
    private const float HEART_SECONDS = 1f;
    private const float HEART_RISE = 18f;
    private const float HEART_DELAY = 0.3f;
    private const int HEART_COUNT = 3;
    private const float HEART_SPACING = 13f;

    private readonly Transform mRoot;
    private readonly float mUnit;
    private readonly int mSortingOrder;

    private DoveStage(Transform root, float unit, int sortingOrder)
    {
        mRoot = root;
        mUnit = unit;
        mSortingOrder = sortingOrder;
    }

    // root의 자리가 (0, 0, 0)이어야 월드 좌표를 그대로 쓸 수 있다.
    public static DoveStage CreateWorld(Transform root, int sortingOrder) => new DoveStage(root, WorldMotion.DOT, sortingOrder);

    public static DoveStage CreateUI(RectTransform root) => new DoveStage(root, 1f, 0);

    public DovePart CreatePart(string partName, int orderOffset = 0) => DovePart.Create(mRoot, partName, mUnit, mSortingOrder + orderOffset);

    public DoveFigure CreateFigure()
    {
        var cargo = CreatePart("DoveCargo");
        return new DoveFigure(CreatePart("Dove", 1), cargo, mUnit);
    }

    // 날아오른 자리에서 깃털이 흔들리며 떨어진다. offsets는 center에서 벗어난 칸.
    public void DropFeathers(Vector2 center, params Vector2[] offsets)
    {
        for (int i = 0; i < offsets.Length; i++)
        {
            int index = i;
            var start = center + offsets[i] * mUnit;
            PlayOnce("Feather", index * FEATHER_DELAY, FEATHER_SECONDS, (part, progress) =>
                part.Show("dove_feather", start + new Vector2(Mathf.Sin(progress * 9f + index) * FEATHER_SWING, -progress * FEATHER_FALL) * mUnit));
        }
    }

    public void RaiseHearts(Vector2 head)
    {
        for (int i = 0; i < HEART_COUNT; i++)
        {
            var start = head + new Vector2((i - 1) * HEART_SPACING, 0f) * mUnit;
            PlayOnce("Heart", i * HEART_DELAY, HEART_SECONDS, (part, progress) => part.Show("dove_heart", start + new Vector2(0f, progress * HEART_RISE * mUnit)));
        }
    }

    private void PlayOnce(string partName, float delay, float seconds, Action<DovePart, float> onProgress)
    {
        var part = CreatePart(partName);
        Observable.Concat(RxTween.Wait(delay), RxTween.Run(seconds, progress => onProgress(part, progress)))
            .Finally(() =>
            {
                if (part != null)
                    UnityEngine.Object.Destroy(part.gameObject);
            })
            .Subscribe()
            .AddTo(part);
    }
}
