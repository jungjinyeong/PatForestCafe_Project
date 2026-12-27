using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using UniRx;
using UnityEngine;

// 레시피 연구소 연출 무대: 배경 + 큰 컵 + 연구 노트 + 그림일기 + 효과음.
// 각 Play*는 구독해야 시작되는 IObservable이고, 호출 측(UIPopupRecipeLab)이 SerialDisposable로 들고 있다가
// 팝업을 닫으면 끊고 Abort()로 원상 복구한다.
public class UIRecipeLabStage : MonoBehaviour
{
    private const float POUR_SECONDS = 0.56f;
    private const float DIARY_SECONDS = 0.35f;
    private const float PICTURE_SECONDS = 0.9f;
    private const float WRITE_SECONDS_PER_CHAR = 0.035f;
    private const float STAMP_PUNCH_SECONDS = 0.12f;
    private const float STAMP_HOLD_SECONDS = 1.1f;
    private const int ICE_COUNT = 4;

    [SerializeField] private UIRecipeLabBackdrop mBackdrop;
    [SerializeField] private UIRecipeCupPainter mCup;
    [SerializeField] private UIRecipeNote mNote;
    [Tooltip("그림일기를 펼치는 전면 레이어(어둡게 깔림, 누르면 건너뜀).")]
    [SerializeField] private GameObject mStudyLayer;
    [SerializeField] private UIRecipeDiary mDiary;

    [Header("Sfx")]
    [SerializeField] private AudioClip[] mClipIceClinks;   // clink1~4 (얼음)
    [SerializeField] private AudioClip mClipPencil;        // 필기
    [SerializeField] private AudioClip mClipPop;           // 그림 완성
    [SerializeField] private AudioClip mClipStamp;         // 도장(clink1)

    public void Init()
    {
        mBackdrop.Init();
        mNote.Init();
        mDiary.Init();
        mStudyLayer.SetActive(false);
    }

    // 시간대에 맞는 배경을 깔고, 낮 기준으로 그린 컵과 노트를 그 빛에 맞춘다.
    public void ShowBackdrop(float hour)
    {
        var tint = mBackdrop.Show(hour);
        mCup.SetTint(tint);
        mNote.SetTint(tint);
    }

    // 정지 상태 그리기(입력 대기).
    public void ShowIdle(eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        mCup.Draw(temp == eDrinkTempType.Hot, sequence);
        mNote.DrawPage(temp, sequence, 1f);
    }

    // 연출을 끝내거나 끊었을 때 원상 복구.
    public void Abort(eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        mStudyLayer.SetActive(false);
        ShowIdle(temp, sequence);
    }

    // 노트 아래쪽 한 줄과 "다시 해 봐요" 도장.
    public void SetNoteMessage(string message, bool isTried) => mNote.SetMessage(message, isTried);

    // 언어 변경: 노트 줄 재료 이름을 다시 쓰게 한다.
    public void RefreshLanguage(eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        mNote.InvalidateLines();
        mNote.DrawPage(temp, sequence, 1f);
    }

    // ICE 선택: 얼음 4개가 차례로 떨어지며 부딪히는 소리가 난다.
    public IObservable<Unit> PlayIce(IReadOnlyList<int> sequence)
    {
        return Observable.Defer(() =>
        {
            int hits = 0;
            return RxTween.Run(DrinkCupPainter.ICE_TOTAL_MS / 1000f, p =>
                {
                    float ms = p * DrinkCupPainter.ICE_TOTAL_MS;
                    while (hits < ICE_COUNT && ms >= DrinkCupPainter.ICE_FALL_MS + hits * DrinkCupPainter.ICE_INTERVAL_MS)
                        PlaySfx(mClipIceClinks[hits++ % mClipIceClinks.Length]);
                    mCup.Draw(false, sequence, 1f, ms);
                })
                .Do(_ => mCup.Draw(false, sequence));
        });
    }

    // 재료 1회 투입: 컵이 차오르고 노트에 연필로 적는다(sequence의 마지막 재료).
    public IObservable<Unit> PlayPour(eDrinkTempType temp, IReadOnlyList<int> sequence)
    {
        return RxTween.Do(() => PlaySfx(mClipPencil))
            .Concat(RxTween.Run(POUR_SECONDS, p =>
            {
                mCup.Draw(temp == eDrinkTempType.Hot, sequence, p);
                mNote.DrawPage(temp, sequence, p);
            }))
            .Concat(RxTween.Do(() => ShowIdle(temp, sequence)))
            .Last();
    }

    // 만들기: 그림일기가 올라옴 → 컵과 재료를 그림 → 글을 적음 → 도장. drinkTid가 0이면 "다시 해 봐요" 도장.
    // 끝나거나 건너뛰면 호출 측이 Abort()로 일기장을 치운다.
    public IObservable<Unit> PlayStudy(eDrinkTempType temp, IReadOnlyList<int> sequence, int drinkTid)
    {
        return Observable.Defer(() =>
        {
            mDiary.Prepare(temp, sequence, drinkTid);
            mDiary.SetEntrance(0f);
            mStudyLayer.SetActive(true);

            var steps = new[]
            {
                RxTween.Run(DIARY_SECONDS, mDiary.SetEntrance),
                RxTween.Do(() => PlaySfx(mClipPencil)),
                RxTween.Run(PICTURE_SECONDS, mDiary.DrawPicture),
                RxTween.Do(() => PlaySfx(mClipPop)),
                RxTween.Do(() => PlaySfx(mClipPencil)),
                RxTween.Run(mDiary.TextLength * WRITE_SECONDS_PER_CHAR, mDiary.DrawText),
                RxTween.Do(() => PlaySfx(mClipStamp)),
                RxTween.Run(STAMP_PUNCH_SECONDS, p => mDiary.ShowStamp(drinkTid != 0, p)),
                RxTween.Wait(STAMP_HOLD_SECONDS),
            };
            return steps.Concat().Last();
        });
    }

    private static void PlaySfx(AudioClip clip) => GameInstance.Sound?.PlaySfx(clip);
}
