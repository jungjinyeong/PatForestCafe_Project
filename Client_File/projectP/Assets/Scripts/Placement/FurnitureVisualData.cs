using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Tilemaps;

// 가구/소품 1개의 아트 설정. 아트 작업자가 Inspector에서 직접 고치는 값만 둔다
// (가격/칸 수/그룹 같은 기획 값과 아이템 아이콘(Atlas/Icon)은 Furniture.csv / SubFurniture.csv).
// 어떤 가구가 이 에셋을 쓰는지는 CSV의 VisualPath(이 에셋의 Addressables 주소)로만 정한다 — 에셋에는 Tid를 두지 않는다.
// 에셋 위치: Datas/Graphic/Furniture/FurnitureVisual/{Tiles|Display|Dining}/, 주소: FurnitureVisual/{에셋명}
// (Tools/Furniture/Register Visual Data Addressables로 일괄 등록).
[CreateAssetMenu(fileName = "FV_", menuName = "Furniture/Visual Data")]
public class FurnitureVisualData : ScriptableObject
{
    // Addressables 주소 = ADDRESS_PREFIX + 에셋명(FurnitureVisualDataTool이 자동 등록). CSV VisualPath에 이 주소를 적는다.
    public const string ADDRESS_PREFIX = "FurnitureVisual/";

    [LabelText("가구 프리팹")]
    [PropertyTooltip("배치할 가구 프리팹(Datas/Graphic/Furniture/FurniturePrefabs, Addressables 등록 필요).")]
    [SerializeField] private AssetReferenceGameObject mPrefab;

    [LabelText("회전 방식")]
    [PropertyTooltip("R키 회전 방식.\n- 회전 없음\n- 일반 가구: 방향별 그림(앞/뒤/옆)으로 바뀌고 차지하는 칸도 같이 돈다\n- 벽가구: 좌우반전만\n- 바닥타일: 그림 자체를 90°씩 회전")]
    [SerializeField] private CTable.eFurnitureOrientMode mOrientMode = CTable.eFurnitureOrientMode.None;

    [Title("방향별 그림")]
    [LabelText("정면")]
    [PropertyTooltip("정면(아래를 보는 방향) 그림. 비어 있으면 프리팹에 지정된 그림을 쓴다.")]
    [SerializeField] private Sprite mFront;
    [LabelText("뒷면")]
    [PropertyTooltip("뒷면(위를 보는 방향) 그림. 비어 있으면 정면 그림을 쓴다. 회전 방식이 '일반 가구'일 때만 쓴다.")]
    [SerializeField] private Sprite mBack;
    [LabelText("옆면")]
    [PropertyTooltip("옆면 그림(오른쪽을 보는 방향 기준, 왼쪽은 FlipX). 비어 있으면 정면 그림을 쓴다. 회전 방식이 '일반 가구'일 때만 쓴다.")]
    [FurnitureDirectionPreview]
    [SerializeField] private Sprite mSide;

    [Title("바닥타일")]
    [LabelText("칠할 타일")]
    [PropertyTooltip("바닥타일(FurnitureType=타일)만 쓴다. 층의 바닥 Tilemap에 칠할 타일 — RuleTile이면 주변 칸에 맞춰 경계/변형 그림이 자동으로 정해진다.\n" +
                     "프리팹/정면 그림은 들고 있는 동안 커서를 따라오는 미리보기로만 쓴다(프로젝트 창 타일 우클릭 Furniture/바닥타일 아트 설정 만들기).")]
    [FloorTilePreview]
    [SerializeField] private TileBase mFloorTile;

    // 가구 색상 1개(상점에서 색을 골라 사고, 색별로 따로 보유·배치한다). 그림이 비어 있으면 위의 기본 방향별 그림을 쓴다.
    [System.Serializable]
    public class ColorVariant
    {
        [LabelText("아이디")]
        [PropertyTooltip("로컬라이즈 키(FurnitureColor/{아이디})에 쓴다. 예: honey_oak")]
        public string Id;
        [LabelText("이름")]
        [PropertyTooltip("한국어 원문(로컬라이즈 키가 없을 때 그대로 보인다). 예: 허니 오크")]
        public string Name;
        [LabelText("스와치 색")]
        [PropertyTooltip("상점 색 선택 동그라미 색")]
        public Color Swatch = Color.white;
        [LabelText("정면")]
        public Sprite Front;
        [LabelText("뒷면")]
        public Sprite Back;
        [LabelText("옆면")]
        public Sprite Side;
    }

    [Title("색상")]
    [LabelText("색상 목록")]
    [PropertyTooltip("비어 있으면 단일 색(위의 기본 그림)이다. 세이브는 목록 순서(번호)로 색을 저장하므로 새 색은 목록 끝에 추가하세요 — 순서를 바꾸거나 중간을 지우면 이미 산 가구의 색이 바뀐다.\n" +
                     "바닥타일·벽지에는 쓰지 않는다.")]
    [SerializeField] private List<ColorVariant> mColorVariants = new List<ColorVariant>();

    public AssetReferenceGameObject Prefab => mPrefab;
    public CTable.eFurnitureOrientMode OrientMode => mOrientMode;
    public Sprite Front => mFront;
    public Sprite Back => mBack;
    public Sprite Side => mSide;
    public TileBase FloorTile => mFloorTile;

    public bool HasColorVariants => mColorVariants != null && mColorVariants.Count > 0;
    // 고를 수 있는 색 수(색 목록이 없으면 단일 색 1).
    public int ColorCount => HasColorVariants ? mColorVariants.Count : 1;

    // 범위를 벗어난 색 번호(아트에서 색을 지운 세이브 등)는 0번 색으로 본다.
    public int ClampColor(int colorIndex) => colorIndex >= 0 && colorIndex < ColorCount ? colorIndex : 0;

    public string GetColorName(int colorIndex)
    {
        var variant = GetVariant(colorIndex);
        return variant == null ? string.Empty : Localize.Get($"FurnitureColor/{variant.Id}", variant.Name);
    }

    public Color GetSwatch(int colorIndex) => GetVariant(colorIndex)?.Swatch ?? Color.white;

    // 색별 그림. 그 색의 그림이 비어 있으면 기본 그림을 쓴다.
    // Unity 오브젝트는 ??로 비교하면 파괴/미지정 판정이 틀릴 수 있어 != null로 고른다.
    public Sprite GetFront(int colorIndex) => Pick(GetVariant(colorIndex)?.Front, mFront);
    public Sprite GetBack(int colorIndex) => Pick(GetVariant(colorIndex)?.Back, mBack);
    public Sprite GetSide(int colorIndex) => Pick(GetVariant(colorIndex)?.Side, mSide);

    private static Sprite Pick(Sprite colorSprite, Sprite baseSprite) => colorSprite != null ? colorSprite : baseSprite;

    private ColorVariant GetVariant(int colorIndex) => HasColorVariants ? mColorVariants[ClampColor(colorIndex)] : null;

#if UNITY_EDITOR
    // Play 중 Inspector에서 값을 바꾸면 발행한다. 가구 테스트 씬(GameModeFurnitureTest)이 받아 배치된 가구 그림을 바로 갱신한다.
    public static event System.Action<FurnitureVisualData> EditorValidated;

    private void OnValidate()
    {
        if (Application.isPlaying)
            EditorValidated?.Invoke(this);
    }
#endif
}
