using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 마을 프리팹 생성기. Tools/Lobby/마을 만들기 — Datas/Graphic/World/Village의 그림으로 World_Village.prefab을 다시 만든다.
// 자리는 모두 마을 그림(1920×540) 왼쪽 위를 (0, 0)으로 본 픽셀이다. 그림을 새로 뽑으면 여기 자리만 맞추고 다시 만든다.
public static class VillageBuilder
{
    private const string ART_FOLDER = "Assets/Datas/Graphic/World/Village/";
    private const string PREFAB_PATH = "Assets/Datas/Graphic/World/World_Village.prefab";
    private const string FARM_PREFAB_PATH = "Assets/Datas/Graphic/World/World_Farm.prefab";
    // Floor.csv의 마을 Tid.
    private const int FLOOR_TID = 11;
    private const int PPU = 32;
    private const int MAX_TEXTURE_SIZE = 2048;
    private static readonly Vector2 PICTURE = new Vector2(1920f, 540f);
    private static readonly Vector2 FOREST = new Vector2(1440f, 345f);
    private static readonly Vector2 GROUND = new Vector2(1920f, 300f);
    private static readonly string[] TIMES = { "day", "dusk", "night" };

    // 그리는 순서. 시간 그림 세 장이 한 칸씩 차지한다. 냥력사무소는 돌길 앞에 있어 걷는 친구들보다 앞이다.
    private const int ORDER_FOREST = -40;
    private const int ORDER_GROUND = -36;
    private const int ORDER_HOUSE = -32;
    private const int ORDER_WALKER = -28;
    private const int ORDER_FRONT_HOUSE = -22;
    private const int ORDER_EFFECT = -18;

    private struct House
    {
        public eVillageHouse Id;
        public string Art;
        public Rect Picture;
        // 비워 두면 그림 전체를 누를 수 있다.
        public Rect Touch;
        public bool IsFront;
    }

    private static readonly House[] HOUSES =
    {
        new House { Id = eVillageHouse.Kitchen, Art = "kitchen", Picture = new Rect(3, 320, 206, 171) },
        new House { Id = eVillageHouse.Cafe, Art = "cafe", Picture = new Rect(226, 274, 276, 226) },
        // 헛간뿐 아니라 울타리 안 어디를 눌러도 된다.
        new House { Id = eVillageHouse.Ranch, Art = "ranch", Picture = new Rect(619, 264, 92, 77), Touch = new Rect(604, 264, 236, 124) },
        new House { Id = eVillageHouse.Farm, Art = "farm", Picture = new Rect(631, 439, 306, 76) },
        new House { Id = eVillageHouse.Office, Art = "cat", Picture = new Rect(1039, 307, 157, 223), IsFront = true },
        new House { Id = eVillageHouse.Wood, Art = "wood", Picture = new Rect(1243, 262, 205, 123) },
        new House { Id = eVillageHouse.Hall, Art = "hall", Picture = new Rect(1448, 287, 246, 214) },
        new House { Id = eVillageHouse.Seed, Art = "seed", Picture = new Rect(1700, 302, 130, 185) },
        new House { Id = eVillageHouse.Post, Art = "post", Picture = new Rect(1827, 319, 91, 161) },
    };

    private static readonly Vector2[] PATH =
    {
        new Vector2(430, 480), new Vector2(560, 440), new Vector2(700, 412), new Vector2(930, 404), new Vector2(1060, 404),
        new Vector2(1180, 406), new Vector2(1262, 418), new Vector2(1330, 436), new Vector2(1392, 464), new Vector2(1440, 496),
        new Vector2(1570, 514), new Vector2(1660, 512), new Vector2(1716, 500), new Vector2(1768, 494), new Vector2(1850, 490),
    };

    private static readonly Vector2[] CHIMNEYS = { new Vector2(175, 322), new Vector2(1356, 266) };
    private static readonly Vector4 POND = new Vector4(546, 372, 38, 11);

    [MenuItem("Tools/Lobby/마을 만들기")]
    public static void Build()
    {
        ImportArt();
        var material = AssetDatabase.LoadAssetAtPath<GameObject>(FARM_PREFAB_PATH).GetComponentInChildren<SpriteRenderer>(true).sharedMaterial;

        var root = new GameObject("World_Village");
        try
        {
            var content = AddChild(root.transform, "Content");
            var dusk = new List<SpriteRenderer>();
            var night = new List<SpriteRenderer>();

            var forest = AddPicture(content, "Forest", "forest", GetCenter(new Rect(Vector2.zero, FOREST)), ORDER_FOREST, material, dusk, night, out _);
            AddPicture(content, "Ground", "ground", GetCenter(new Rect(new Vector2(0f, PICTURE.y - GROUND.y), GROUND)), ORDER_GROUND, material, dusk, night, out _);

            var houses = HOUSES.Select(h => AddHouse(content, h, material, dusk, night)).ToArray();
            var walkers = new[]
            {
                AddWalker(content, "Walker_Cat", "village_walk_cat_v01", 8f, 24f, 30f, ORDER_WALKER, material),
                AddWalker(content, "Walker_Rabbit", "village_walk_rabbit_v01", 14f, 18f, 70f, ORDER_WALKER + 2, material),
            };
            var effects = AddEffects(content, material);

            AddGroup(root);
            var view = new SerializedObject(root.AddComponent<VillagePlaceView>());
            view.FindProperty("mContent").objectReferenceValue = content.gameObject;
            SetArray(view.FindProperty("mDuskLayers"), dusk.ToArray());
            SetArray(view.FindProperty("mNightLayers"), night.ToArray());
            view.FindProperty("mForest").objectReferenceValue = forest;
            view.FindProperty("mForestWidth").floatValue = FOREST.x / PPU;
            view.FindProperty("mSize").vector2Value = PICTURE / PPU;
            view.FindProperty("mStartPoint").objectReferenceValue = houses[System.Array.FindIndex(HOUSES, h => h.Id == eVillageHouse.Cafe)].transform;
            SetArray(view.FindProperty("mHouses"), houses);
            SetArray(view.FindProperty("mWalkers"), walkers);
            view.FindProperty("mEffects").objectReferenceValue = effects;
            view.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Debug.Log($"[VillageBuilder] {PREFAB_PATH}를 만들었습니다.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static VillageHouseView AddHouse(Transform parent, House house, Material material, List<SpriteRenderer> dusk, List<SpriteRenderer> night)
    {
        var holder = AddChild(parent, "House_" + house.Id);
        holder.localPosition = GetCenter(house.Picture);
        holder.gameObject.layer = LayerMask.NameToLayer("Furniture");

        var touch = house.Touch.width > 0f ? house.Touch : house.Picture;
        var collider = holder.gameObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = touch.size / PPU;
        collider.offset = GetCenter(touch) - GetCenter(house.Picture);

        var picture = AddPicture(holder, "Picture", house.Art, Vector3.zero, house.IsFront ? ORDER_FRONT_HOUSE : ORDER_HOUSE, material, dusk, night, out var day);
        var view = holder.gameObject.AddComponent<VillageHouseView>();
        var data = new SerializedObject(view);
        data.FindProperty("mHouse").enumValueIndex = (int)house.Id;
        data.FindProperty("mPicture").objectReferenceValue = picture;
        data.FindProperty("mRenderer").objectReferenceValue = day;
        data.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private static VillageWalker AddWalker(Transform parent, string name, string art, float offsetY, float speed, float phase, int order, Material material)
    {
        var holder = AddChild(parent, name);
        AddRenderer(AddChild(holder, "Shadow"), LoadSprite("village_walk_shadow_v01"), order, material);
        var renderer = AddRenderer(AddChild(holder, "Picture"), null, order + 1, material);

        var frames = LoadSheet(art);
        renderer.sprite = frames[0];
        // 그림의 발끝이 길 위에 오게 반 장 올린다.
        renderer.transform.localPosition = Vector3.up * (frames[0].rect.height * 0.5f / PPU);

        var walker = holder.gameObject.AddComponent<VillageWalker>();
        var data = new SerializedObject(walker);
        data.FindProperty("mRenderer").objectReferenceValue = renderer;
        SetArray(data.FindProperty("mFrames"), frames);
        var path = data.FindProperty("mPath");
        path.arraySize = PATH.Length;
        for (int i = 0; i < PATH.Length; i++)
            path.GetArrayElementAtIndex(i).vector2Value = ToLocal(PATH[i] + Vector2.up * offsetY);
        data.FindProperty("mSpeed").floatValue = speed / PPU;
        data.FindProperty("mPhase").floatValue = phase;
        data.ApplyModifiedPropertiesWithoutUndo();
        return walker;
    }

    private static VillageEffects AddEffects(Transform parent, Material material)
    {
        var effects = AddChild(parent, "Effects").gameObject.AddComponent<VillageEffects>();
        var data = new SerializedObject(effects);
        SetArray(data.FindProperty("mSmokeSprites"), LoadSheet("village_smoke_v01"));
        data.FindProperty("mRippleSprite").objectReferenceValue = LoadSprite("village_ripple_v01");
        SetArray(data.FindProperty("mLeafSprites"), LoadSheet("village_leaf_v01"));
        SetArray(data.FindProperty("mButterflySprites"), LoadSheet("village_butterfly_v01"));
        data.FindProperty("mFireflySprite").objectReferenceValue = LoadSprite("village_firefly_v01");
        data.FindProperty("mMaterial").objectReferenceValue = material;
        data.FindProperty("mPictureSize").vector2Value = PICTURE;
        var chimneys = data.FindProperty("mChimneys");
        chimneys.arraySize = CHIMNEYS.Length;
        for (int i = 0; i < CHIMNEYS.Length; i++)
            chimneys.GetArrayElementAtIndex(i).vector2Value = CHIMNEYS[i];
        data.FindProperty("mPond").vector4Value = POND;
        data.FindProperty("mSortingOrder").intValue = ORDER_EFFECT;
        data.ApplyModifiedPropertiesWithoutUndo();
        return effects;
    }

    private static void AddGroup(GameObject root)
    {
        var data = new SerializedObject(root.AddComponent<WaypointGroup>());
        data.FindProperty("mOrder").intValue = FLOOR_TID;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // 낮 그림 위에 저녁, 밤 그림을 겹친다. 저녁과 밤은 처음에 꺼 둔다.
    private static Transform AddPicture(Transform parent, string name, string art, Vector3 position, int order, Material material,
        List<SpriteRenderer> dusk, List<SpriteRenderer> night, out SpriteRenderer day)
    {
        var holder = AddChild(parent, name);
        holder.localPosition = position;
        var layers = new SpriteRenderer[TIMES.Length];
        for (int i = 0; i < TIMES.Length; i++)
        {
            layers[i] = AddRenderer(AddChild(holder, TIMES[i]), LoadSprite($"village_{art}_{TIMES[i]}_v01"), order + i, material);
            layers[i].enabled = i == 0;
        }
        day = layers[0];
        dusk.Add(layers[1]);
        night.Add(layers[2]);
        return holder;
    }

    private static SpriteRenderer AddRenderer(Transform target, Sprite sprite, int order, Material material)
    {
        var renderer = target.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Transform AddChild(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    #region 좌표와 그림

    private static Vector2 GetCenter(Rect pixels) => ToLocal(pixels.center);

    private static Vector2 ToLocal(Vector2 pixel) => new Vector2(pixel.x - PICTURE.x * 0.5f, PICTURE.y * 0.5f - pixel.y) / PPU;

    private static Sprite LoadSprite(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ART_FOLDER + name + ".png");
        if (sprite == null)
            throw new System.IO.FileNotFoundException($"마을 그림이 없습니다: {ART_FOLDER}{name}.png");
        return sprite;
    }

    private static Sprite[] LoadSheet(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(ART_FOLDER + name + ".png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();

    private static void ImportArt()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ART_FOLDER.TrimEnd('/') }).Distinct())
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            int cellWidth = GetCellWidth(System.IO.Path.GetFileNameWithoutExtension(path));

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = cellWidth > 0 ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = MAX_TEXTURE_SIZE;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            if (cellWidth > 0)
                Slice(importer, path, cellWidth);
            importer.SaveAndReimport();
        }
    }

    // 여러 장이 가로로 이어진 그림의 한 장 너비. 한 장짜리면 0.
    private static int GetCellWidth(string name)
    {
        switch (name)
        {
            case "village_walk_cat_v01":
            case "village_walk_rabbit_v01": return 64;
            case "village_smoke_v01": return 8;
            case "village_butterfly_v01": return 6;
            case "village_leaf_v01": return 4;
            default: return 0;
        }
    }

    private static void Slice(TextureImporter importer, string path, int cellWidth)
    {
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        var sheet = new SpriteMetaData[width / cellWidth];
        for (int i = 0; i < sheet.Length; i++)
        {
            sheet[i] = new SpriteMetaData
            {
                name = $"{name}_{i}",
                rect = new Rect(i * cellWidth, 0f, cellWidth, height),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            };
        }
#pragma warning disable CS0618 // 가로 한 줄 자르기에는 예전 API로 충분하다(LobbyMapBuilder와 같은 방식).
        importer.spritesheet = sheet;
#pragma warning restore CS0618
    }

    #endregion
}
