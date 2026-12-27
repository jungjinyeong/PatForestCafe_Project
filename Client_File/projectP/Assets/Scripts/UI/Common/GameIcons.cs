using Extension;
using UnityEngine;

// 표에 그림이 따로 없는 작은 그림들: 날씨, 월드 말풍선(world_), 연구권·칸 늘리기 같은 상품(icon_).
// GameIconAtlas(Datas/Graphic/UI/Atlas/Icons/Game 폴더)에서 파일 이름으로 찾는다.
public static class GameIcons
{
    private const string ATLAS = "GameIconAtlas";

    public static Sprite Get(string iconName) => ExtensionUI.GetAtlasSprite(ATLAS, iconName);
}
