using UnityEngine;

// 음료 컵 그림 재료(빈 잔·크림 텍스처). DrinkPortrait가 Addressables 주소 DrinkPortrait.CUP_ART_ADDRESS로 불러 쓴다.
// 텍스처는 Read/Write가 켜져 있어야 한다(DrinkCupPainter가 픽셀을 읽는다).
[CreateAssetMenu(fileName = "DrinkCupArt", menuName = "Drink/Drink Cup Art")]
public class DrinkCupArt : ScriptableObject
{
    [SerializeField] private Texture2D mHotFrame;
    [SerializeField] private Texture2D mHotGlass;
    [SerializeField] private Texture2D mIceFrame;
    [SerializeField] private Texture2D mIceGlass;
    [SerializeField] private Texture2D mCream;

    public DrinkCupPainter CreatePainter()
    {
        return new DrinkCupPainter(mHotFrame, mHotGlass, mIceFrame, mIceGlass, mCream);
    }
}
