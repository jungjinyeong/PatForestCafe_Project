using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 컵 한 개를 RawImage에 보여 준다. 그리기는 DrinkCupPainter가 한다. 연구 화면은 큰 컵, 그림일기는 작은 컵을 쓴다.
public class UIRecipeCupPainter : MonoBehaviour
{
    [SerializeField] private RawImage mImage;
    [SerializeField] private DrinkCupArt mArt;
    [SerializeField] private bool mIsLarge = true;

    private DrinkCupPainter mPainter;
    private Texture2D mTexture;

    private void OnDestroy()
    {
        if (mTexture != null) Destroy(mTexture);
    }

    public void SetTint(Color tint) => mImage.color = tint;

    // pour = 마지막 재료 투입 진행률(0→1), iceMs = 얼음 낙하 경과(ms, 음수 = 정지 상태), isFinal = 가득 채운 완성 음료.
    public void Draw(bool isHot, IReadOnlyList<int> selected, float pour = 1f, float iceMs = -1f, bool isFinal = false)
    {
        if (mTexture == null)
        {
            mPainter = mArt.CreatePainter(mIsLarge);
            mTexture = mPainter.CreateTexture(name);
            mImage.texture = mTexture;
        }
        mPainter.Draw(mTexture, isHot, selected, pour, iceMs, isFinal);
    }
}
