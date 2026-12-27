using Extension;
using UnityEngine;

// 연구 화면에서만 쓰는 재료 그림(RecipeLabAtlas = Datas/Graphic/UI/Atlas/Icons/RecipeLab 폴더, rlab_ing_{Tid}).
// 다른 화면의 작은 재료 그림은 Ingredient.csv의 Atlas/Icon(StorageModel.GetIcon)을 쓴다.
public static class RecipeLabIcons
{
    private const string ATLAS = "RecipeLabAtlas";

    // 선반 칸(높이 47까지).
    public static Sprite GetLarge(int ingredientTid) => Get(ingredientTid, string.Empty);

    // 그림일기(높이 34까지).
    public static Sprite GetMedium(int ingredientTid) => Get(ingredientTid, "_m");

    // 노트 한 줄(높이 25까지).
    public static Sprite GetSmall(int ingredientTid) => Get(ingredientTid, "_s");

    // 연구실 그림이 아직 없는 재료는 창고 그림으로 보인다.
    private static Sprite Get(int ingredientTid, string suffix)
    {
        var sprite = ExtensionUI.GetAtlasSprite(ATLAS, $"rlab_ing_{ingredientTid}{suffix}");
        return sprite != null ? sprite : GameInstance.Model.Storage.GetIcon(ingredientTid);
    }
}
