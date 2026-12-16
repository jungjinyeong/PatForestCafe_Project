using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

// 레시피 연구소 연출 무대: 컵(UIRecipeCupPainter) + 연구 노트(UIRecipeNote) + 효과음.
// 웹 시안 G(CafeG.html)의 타이밍을 그대로 쓴다. 각 Play*는 구독해야 시작되는 IObservable이고,
// 호출 측(UIPopupRecipeLab)이 SerialDisposable로 들고 있다가 팝업을 닫으면 끊고 Abort()로 원상 복구한다.
public class UIRecipeLabStage : MonoBehaviour
{
    private const float POUR_SECONDS = 0.56f;
    private const float REPLAY_PAUSE_SECONDS = 0.18f;
    private const float ZOOM_SECONDS = 0.4f;
    private const float SKETCH_CUP_SECONDS = 0.7f;
    private const float SKETCH_STROKE_SECONDS = 0.26f;
    private const int SKETCH_CUP_INDEX = 2;
    private const float GATHER_SECONDS = 0.55f;
    private const float BURST_SECONDS = 0.56f;
    private const float STAMP_PUNCH_SECONDS = 0.12f;
    private const float STAMP_HOLD_SECONDS = 0.65f;

    [SerializeField] private UIRecipeCupPainter mCup;
    [SerializeField] private UIRecipeNote mNote;

    [Header("Note Zoom")]
    [SerializeField] private RectTransform mNoteHome;      // 평소 노트 자리(우측)
    [SerializeField] private RectTransform mStudyLayer;    // 확대 시 노트를 옮길 전면 레이어(어둡게 깔림, 입력 차단)
    [SerializeField] private float mHomeScale = 0.4f;
    [SerializeField] private float mHomeRotation = 3f;
    [SerializeField] private float mStudyScale = 0.92f;

    [Header("Sfx")]
    [SerializeField] private AudioClip[] mClipIceClinks;   // clink1~4 (얼음)
    [SerializeField] private AudioClip mClipPencil;        // 필기
    [SerializeField] private AudioClip mClipPop;           // 완성
    [SerializeField] private AudioClip mClipStamp;         // 도장(clink1)

    private readonly List<int> mReplaySequence = new();
    private Texture2D mFinalDrink;
    private Texture2D mDiscoveredDrink;   // 보관 전 발견 결과 전용(다음 연구가 덮어쓰지 않도록 분리)

    public Texture FinalDrink => mFinalDrink;
    public Texture DiscoveredDrink => mDiscoveredDrink;

    private void OnDestroy()
    {
        if (mFinalDrink != null) Destroy(mFinalDrink);
        if (mDiscoveredDrink != null) Destroy(mDiscoveredDrink);
    }

    public void Init()
    {
        mNote.Init();
        RestoreNoteHome();
    }

    // 정지 상태 그리기(입력 대기).
    public void ShowIdle(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        mCup.Draw(temp == CTable.eDrinkTempType.Hot, sequence);
        mNote.DrawPage(temp, sequence, 1f, false);
    }

    // 연출을 끊었을 때 원상 복구(노트 제자리, 스케치·도장 정리).
    public void Abort(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        RestoreNoteHome();
        mNote.ClearStudy();
        ShowIdle(temp, sequence);
    }

    // 완성 음료(수위 가득) 그림을 만든다. 결과 화면과 노트에서 튀어나오는 음료가 같이 쓴다.
    public Texture BuildFinalDrink(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        mFinalDrink = mCup.RenderFinal(temp == CTable.eDrinkTempType.Hot, sequence, mFinalDrink);
        return mFinalDrink;
    }

    // 방금 만든 완성 음료 그림을 발견 결과용 텍스처로 복사한다.
    public Texture SnapshotDiscoveredDrink()
    {
        if (mFinalDrink == null) return null;

        if (mDiscoveredDrink == null || mDiscoveredDrink.width != mFinalDrink.width || mDiscoveredDrink.height != mFinalDrink.height)
        {
            if (mDiscoveredDrink != null) Destroy(mDiscoveredDrink);
            mDiscoveredDrink = new Texture2D(mFinalDrink.width, mFinalDrink.height, mFinalDrink.format, false)
            {
                filterMode = mFinalDrink.filterMode,
                wrapMode = mFinalDrink.wrapMode,
                name = "RecipeLab_DiscoveredDrink",
            };
        }

        mDiscoveredDrink.SetPixels32(mFinalDrink.GetPixels32());
        mDiscoveredDrink.Apply(false);
        return mDiscoveredDrink;
    }

    // 언어 변경: 노트 줄 재료 이름을 다시 쓰게 한다.
    public void RefreshLanguage()
    {
        mNote.InvalidateLines();
    }

    #region Ice / Pour / Replay

    // ICE 선택: 얼음 4개가 128ms 간격으로 떨어지고 345ms부터 충돌음 4번, 총 945ms.
    public IObservable<Unit> PlayIce(IReadOnlyList<int> sequence)
    {
        return Observable.Defer(() =>
        {
            int hits = 0;
            return RxTween.Run(UIRecipeCupPainter.ICE_TOTAL_MS / 1000f, p =>
                {
                    float ms = p * UIRecipeCupPainter.ICE_TOTAL_MS;
                    while (hits < 4 && ms >= UIRecipeCupPainter.ICE_FALL_MS + hits * UIRecipeCupPainter.ICE_INTERVAL_MS)
                        PlaySfx(GetClink(hits++));
                    mCup.Draw(false, sequence, 1f, ms);
                })
                .Do(_ => mCup.Draw(false, sequence));
        });
    }

    // 재료 1회 투입: 560ms 동안 액체가 차오르고 노트에 연필로 기록(sequence의 마지막 재료).
    public IObservable<Unit> PlayPour(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        bool hot = temp == CTable.eDrinkTempType.Hot;
        return RxTween.Do(() => PlaySfx(mClipPencil))
            .Concat(RxTween.Run(POUR_SECONDS, p =>
            {
                mCup.Draw(hot, sequence, p);
                mNote.DrawPage(temp, sequence, p, false);
            }))
            .Concat(RxTween.Do(() => ShowIdle(temp, sequence)))
            .Last();
    }

    // 투입 다시 보기: 빈 잔 → (ICE면 얼음) → 180ms 쉼 → 투입 순서대로 투입+필기. 소모·발견 없음.
    public IObservable<Unit> PlayReplay(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        var snapshot = sequence.ToList();
        var steps = new List<IObservable<Unit>>
        {
            RxTween.Do(() =>
            {
                mReplaySequence.Clear();
                ShowIdle(temp, mReplaySequence);
            }),
        };

        if (temp == CTable.eDrinkTempType.Ice)
            steps.Add(PlayIce(mReplaySequence));

        steps.Add(RxTween.Wait(REPLAY_PAUSE_SECONDS));

        foreach (int tid in snapshot)
        {
            steps.Add(RxTween.Do(() => mReplaySequence.Add(tid)));
            steps.Add(PlayPour(temp, mReplaySequence));
        }

        steps.Add(RxTween.Do(() => ShowIdle(temp, snapshot)));
        return steps.Concat().Last();
    }

    #endregion

    #region Study (제작하기)

    // 1) 노트 중앙 확대 400ms → 2) 동그라미·화살표·컵 스케치(컵 700ms, 나머지 260ms, 휘핑은 선택 시)
    // → 3) 재료가 550ms 동안 모이고 560ms 동안 음료가 튀어나옴 → 4) 도장 후 650ms 대기 → 노트 제자리.
    // success=false(일치 레시피 없음)이면 음료 없이 연기만 피어오르고 "개발 실패" 도장.
    public IObservable<Unit> PlayStudy(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence, bool success)
    {
        var snapshot = sequence.ToList();
        bool hot = temp == CTable.eDrinkTempType.Hot;
        var drink = success ? BuildFinalDrink(temp, snapshot) : null;

        var steps = new List<IObservable<Unit>> { PlayZoomIn(temp, snapshot) };

        steps.Add(RxTween.Do(() => mNote.PrepareSketch(hot, snapshot.Distinct().Count(), snapshot.Contains(RecipeLabModel.WHIPPED_CREAM_TID))));
        int strokeCount = 4 + (snapshot.Contains(RecipeLabModel.WHIPPED_CREAM_TID) ? 1 : 0);
        for (int i = 0; i < strokeCount; i++)
        {
            int index = i;
            steps.Add(RxTween.Do(() => PlaySfx(mClipPencil)));
            steps.Add(RxTween.Run(index == SKETCH_CUP_INDEX ? SKETCH_CUP_SECONDS : SKETCH_STROKE_SECONDS, p => mNote.DrawSketch(index, p)));
        }

        steps.Add(RxTween.Run(GATHER_SECONDS, p => mNote.DrawGather(snapshot, p)));
        steps.Add(RxTween.Do(() => PlaySfx(mClipPop)));
        steps.Add(RxTween.Run(BURST_SECONDS, p => mNote.DrawBurst(drink, p)));
        steps.Add(RxTween.Do(() => PlaySfx(mClipStamp)));
        steps.Add(RxTween.Run(STAMP_PUNCH_SECONDS, p => mNote.ShowStamp(success, p)));
        steps.Add(RxTween.Wait(STAMP_HOLD_SECONDS - STAMP_PUNCH_SECONDS));
        steps.Add(RxTween.Do(() =>
        {
            RestoreNoteHome();
            mNote.ClearStudy();
            ShowIdle(temp, snapshot);
        }));

        return steps.Concat().Last();
    }

    private IObservable<Unit> PlayZoomIn(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        return Observable.Defer(() =>
        {
            var note = (RectTransform)mNote.transform;
            mStudyLayer.gameObject.SetActive(true);
            note.SetParent(mStudyLayer, true);
            mNote.DrawPage(temp, sequence, 1f, true);

            var fromPos = note.anchoredPosition;
            var fromScale = note.localScale.x;
            var fromRot = note.localEulerAngles.z;
            if (fromRot > 180f) fromRot -= 360f;

            return RxTween.Run(ZOOM_SECONDS, p =>
            {
                float e = 1f - (1f - p) * (1f - p);   // ease-out
                note.anchoredPosition = Vector2.LerpUnclamped(fromPos, Vector2.zero, e);
                note.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, mStudyScale, e);
                note.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(fromRot, 0f, e));
            });
        });
    }

    private void RestoreNoteHome()
    {
        var note = (RectTransform)mNote.transform;
        note.SetParent(mNoteHome, false);
        note.anchorMin = note.anchorMax = new Vector2(0.5f, 0.5f);
        note.anchoredPosition = Vector2.zero;
        note.localScale = Vector3.one * mHomeScale;
        note.localRotation = Quaternion.Euler(0f, 0f, mHomeRotation);
        mStudyLayer.gameObject.SetActive(false);
        mNote.HidePencil();
    }

    #endregion

    private AudioClip GetClink(int index)
    {
        return mClipIceClinks != null && mClipIceClinks.Length > 0 ? mClipIceClinks[index % mClipIceClinks.Length] : null;
    }

    private static void PlaySfx(AudioClip clip)
    {
        GameInstance.Sound?.PlaySfx(clip);
    }
}
