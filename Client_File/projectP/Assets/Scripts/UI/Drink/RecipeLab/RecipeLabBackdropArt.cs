using UnityEngine;

// 연구실 배경 한 벌(낮, 저녁, 밤). 배경이 커서 보이는 시간대의 것만 Addressables 주소 RecipeLab/Backdrop{시간대}로 불러 쓴다.
[CreateAssetMenu(fileName = "RecipeLabBackdrop", menuName = "Drink/Recipe Lab Backdrop")]
public class RecipeLabBackdropArt : ScriptableObject
{
    [Header("창밖")]
    [SerializeField] private Sprite mViewBack;
    [SerializeField] private Sprite[] mWater;
    [SerializeField] private Sprite mDuck;
    [SerializeField] private Sprite mViewFront;
    [Header("방")]
    [SerializeField] private Sprite mRoom;
    [SerializeField] private Sprite mTable;
    [Tooltip("낮 기준으로 그린 컵과 노트에 곱하는 색.")]
    [SerializeField] private Color mForegroundTint = Color.white;

    public Sprite ViewBack => mViewBack;
    public Sprite[] Water => mWater;
    public Sprite Duck => mDuck;
    public Sprite ViewFront => mViewFront;
    public Sprite Room => mRoom;
    public Sprite Table => mTable;
    public Color ForegroundTint => mForegroundTint;
}
