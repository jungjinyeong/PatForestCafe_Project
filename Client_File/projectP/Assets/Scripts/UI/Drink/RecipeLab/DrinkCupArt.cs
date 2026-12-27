using System;
using UnityEngine;

// 음료 컵 그림 재료. 큰 컵(연구 화면)과 작은 컵(그림일기, 아이콘 없는 음료)의 두 벌이다.
// DrinkPortrait가 Addressables 주소 DrinkPortrait.CUP_ART_ADDRESS로 불러 쓴다.
// 텍스처는 Read/Write가 켜져 있어야 한다(DrinkCupPainter가 픽셀을 읽는다).
[CreateAssetMenu(fileName = "DrinkCupArt", menuName = "Drink/Drink Cup Art")]
public class DrinkCupArt : ScriptableObject
{
    // 컵 안에 가라앉는 재료 조각. 물·시럽처럼 녹는 재료는 넣지 않는다.
    [Serializable]
    public class Piece
    {
        public int IngredientTid;
        public Texture2D[] Textures;
    }

    [Serializable]
    public class CupSet
    {
        public Texture2D HotBack;
        public Texture2D HotFront;
        public Texture2D IceBack;
        public Texture2D IceFront;
        public Texture2D Cream;
        [Tooltip("크림을 얹은 ICE 컵의 뚜껑.")]
        public Texture2D Dome;
        public Texture2D[] Cubes;
        public Piece[] Pieces;
    }

    [SerializeField] private CupSet mLarge;
    [SerializeField] private CupSet mSmall;

    public DrinkCupPainter CreatePainter(bool isLarge) => new DrinkCupPainter(isLarge ? mLarge : mSmall, isLarge ? 1f : 0.5f);
}
