using Extension;
using UnityEngine;
using UnityEngine.UI;

// 연구실 배경. 게임 시각에 맞는 한 벌(RecipeLabBackdropArt)을 불러 겹쳐 놓고, 냇물 그림을 돌린다.
// 화면을 보는 동안 영업 시계가 멈추므로 열 때 한 번만 고른다.
public class UIRecipeLabBackdrop : MonoBehaviour
{
    private const string ADDRESS = "RecipeLab/Backdrop";
    private const float WATER_FRAME_SECONDS = 1f / 8f;

    [SerializeField] private Image mViewBack;
    [SerializeField] private Image mWater;
    [SerializeField] private Image[] mDucks;
    [SerializeField] private Image mViewFront;
    [SerializeField] private Image mRoom;
    [SerializeField] private Image mTable;
    [Header("Hour")]
    [SerializeField] private float mDayHour = 6f;
    [SerializeField] private float mDuskHour = 17f;
    [SerializeField] private float mNightHour = 20f;

    private RecipeLabBackdropArt mArt;
    private string mAddress;
    private int mWaterFrame;

    public void Init() => this.RepeatWhileActive(WATER_FRAME_SECONDS, NextWaterFrame);

    // 앞에 놓인 컵과 노트에 곱할 색을 돌려준다.
    public Color Show(float hour)
    {
        string address = ADDRESS + (hour < mDayHour || hour >= mNightHour ? "Night" : hour >= mDuskHour ? "Dusk" : "Day");
        if (mArt == null || mAddress != address)
            Load(address);
        return mArt != null ? mArt.ForegroundTint : Color.white;
    }

    private void Load(string address)
    {
        var art = GameInstance.Resource.LoadSync<RecipeLabBackdropArt>(address);
        if (art == null)
            return;

        string previous = mArt != null ? mAddress : null;
        mArt = art;
        mAddress = address;
        mWaterFrame = 0;
        mViewBack.sprite = art.ViewBack;
        mWater.sprite = art.Water[0];
        foreach (var duck in mDucks)
            duck.sprite = art.Duck;
        mViewFront.sprite = art.ViewFront;
        mRoom.sprite = art.Room;
        mTable.sprite = art.Table;

        if (previous != null)
            GameInstance.Resource.Unload(previous);
    }

    private void NextWaterFrame()
    {
        if (mArt == null)
            return;
        mWaterFrame = (mWaterFrame + 1) % mArt.Water.Length;
        mWater.sprite = mArt.Water[mWaterFrame];
    }
}
