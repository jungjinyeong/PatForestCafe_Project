using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Extension;

// 메뉴(음료·디저트) 그림 한 곳: 메뉴 아이콘 리소스(MenuItem.csv Atlas/Icon)가 있으면 그것을,
// 아이콘이 아직 없는 음료는 Drink.csv에 등록된 온도·재료 순서로 그린 컵 그림을 쓴다(레시피 연구소 결과·도감 공용).
// 컵 그림은 음료당 한 번만 그려 스프라이트로 캐싱한다(테이블이 런타임에 바뀌지 않으므로 무효화 불필요).
public static class DrinkPortrait
{
    public const string CUP_ART_ADDRESS = "RecipeLab/DrinkCupArt";
    private const float PIXELS_PER_UNIT = 100f;

    private static readonly Dictionary<int, Sprite> sPaintedCache = new();
    private static DrinkCupPainter sPainter;
    private static bool sPainterFailed;

    // 메뉴 아이콘 리소스. 없으면 null.
    public static Sprite GetIcon(int menuTid)
    {
        if (menuTid <= 0) return null;
        var row = GameInstance.Table.Get<CTable.MenuItemRow>(menuTid);
        return row == null ? null : ExtensionUI.GetAtlasSprite(row.Atlas, row.Icon);
    }

    // 아이콘 → (음료면) 컵 그림 순서로 찾는다. 둘 다 없으면 null.
    public static Sprite Get(int menuTid)
    {
        var icon = GetIcon(menuTid);
        return icon != null ? icon : GetPainted(menuTid);
    }

    // Image에 메뉴 그림을 띄운다. 그림이 없으면 Image를 끈다(SetSpriteEx와 같은 규칙).
    public static void Apply(Image image, int menuTid)
    {
        if (image == null) return;
        var sprite = Get(menuTid);
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private static Sprite GetPainted(int drinkTid)
    {
        // (object)!=null && ==null : 캐싱된 스프라이트가 파괴된 경우(도메인 리로드 생략 등) 다시 그린다.
        if (sPaintedCache.TryGetValue(drinkTid, out var cached) && !((object)cached != null && cached == null))
            return cached;

        if (GameInstance.Table.Get<CTable.DrinkRow>(drinkTid) == null)
            return null;

        var painter = GetPainter();
        if (painter == null)
            return null;

        var texture = painter.RenderDrink(drinkTid, null);
        texture.name = $"DrinkPortrait_{drinkTid}";
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), PIXELS_PER_UNIT);
        sprite.name = texture.name;
        sPaintedCache[drinkTid] = sprite;
        return sprite;
    }

    private static DrinkCupPainter GetPainter()
    {
        if (sPainter != null || sPainterFailed)
            return sPainter;

        var art = GameInstance.Resource.LoadSync<DrinkCupArt>(CUP_ART_ADDRESS);
        if (art == null)
        {
            // 없는 주소에 매번 로드·에러 로그가 쌓이지 않도록 실패도 기억한다.
            sPainterFailed = true;
            Logger.Error($"[DrinkPortrait] 컵 그림 에셋을 찾을 수 없습니다: {CUP_ART_ADDRESS}");
            return null;
        }

        sPainter = art.CreatePainter();
        return sPainter;
    }
}
