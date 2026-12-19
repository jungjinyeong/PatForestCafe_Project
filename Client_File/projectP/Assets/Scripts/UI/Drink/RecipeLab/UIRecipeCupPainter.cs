using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 레시피 연구소 메인 컵(RawImage). 그리기는 DrinkCupPainter가 하고, 여기서는 컵 텍스처 참조와 표시만 맡는다.
public class UIRecipeCupPainter : MonoBehaviour
{
    public const float ICE_INTERVAL_MS = DrinkCupPainter.ICE_INTERVAL_MS;
    public const float ICE_FALL_MS = DrinkCupPainter.ICE_FALL_MS;
    public const float ICE_TOTAL_MS = DrinkCupPainter.ICE_TOTAL_MS;

    [SerializeField] private RawImage mImage;
    [Header("Cup (Read/Write 텍스처)")]
    [SerializeField] private Texture2D mHotFrame;
    [SerializeField] private Texture2D mHotGlass;
    [SerializeField] private Texture2D mIceFrame;
    [SerializeField] private Texture2D mIceGlass;
    [SerializeField] private Texture2D mCream;

    private DrinkCupPainter mPainter;
    private Texture2D mTexture;

    private void OnDestroy()
    {
        if (mTexture != null) Destroy(mTexture);
    }

    // 현재 상태를 메인 컵에 그린다. pour = 마지막 재료 투입 진행률(0→1), iceMs = 얼음 낙하 경과(ms, 음수 = 정지 상태).
    public void Draw(bool hot, IReadOnlyList<int> selected, float pour = 1f, float iceMs = -1f)
    {
        if (mTexture == null)
        {
            mTexture = DrinkCupPainter.CreateTexture("RecipeLabCup");
            mImage.texture = mTexture;
        }

        GetPainter().Draw(mTexture, hot, selected, pour, iceMs);
    }

    private DrinkCupPainter GetPainter()
    {
        return mPainter ??= new DrinkCupPainter(mHotFrame, mHotGlass, mIceFrame, mIceGlass, mCream);
    }
}
