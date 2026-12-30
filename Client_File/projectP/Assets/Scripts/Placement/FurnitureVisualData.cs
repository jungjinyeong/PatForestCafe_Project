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
    [LabelText("옆면 (오른쪽)")]
    [PropertyTooltip("오른쪽을 보는 옆면 그림. 비어 있으면 정면 그림을 쓴다. 회전 방식이 '일반 가구'일 때만 쓴다.")]
    [SerializeField] private Sprite mSide;
    [LabelText("옆면 (왼쪽)")]
    [PropertyTooltip("왼쪽을 보는 옆면 그림. 비어 있으면 오른쪽 옆면을 좌우반전해서 쓴다.")]
    [FurnitureDirectionPreview]
    [SerializeField] private Sprite mSideLeft;

    // 상태 그림(꺼진 키오스크, 빈 우편함 등) 1개의 방향별 그림.
    [System.Serializable]
    public class StateDirectionSprites
    {
        [LabelText("상태 정면")]
        [PropertyTooltip("프리팹의 시설 컴포넌트에 넣은 상태 그림(예: 꺼진 키오스크). 이 그림을 보여 줄 차례에 방향별 그림을 아래에서 고른다.")]
        public Sprite State;
        [LabelText("뒷면")]
        public Sprite Back;
        [LabelText("옆면 (오른쪽)")]
        public Sprite Side;
        [LabelText("옆면 (왼쪽)")]
        public Sprite SideLeft;
    }

    [LabelText("앞쪽 그림 (뒷면)")]
    [PropertyTooltip("안에 사람이 서는 가구(ㄷ자 계산대)만 쓴다. 안에 선 사람보다 앞에 겹쳐 그릴 부분이고, 그림 아래쪽이 가구 그림 아래쪽과 맞아야 한다.")]
    [SerializeField] private Sprite mBackFrontLayer;
    [LabelText("앞쪽 그림 (오른쪽)")]
    [SerializeField] private Sprite mSideFrontLayer;
    [LabelText("앞쪽 그림 (왼쪽)")]
    [SerializeField] private Sprite mSideLeftFrontLayer;

    [LabelText("상태별 방향 그림")]
    [PropertyTooltip("상태에 따라 그림이 바뀌는 가구만 쓴다. 목록에 없거나 비어 있는 방향은 위의 기본 방향별 그림을 쓴다.")]
    [SerializeField] private List<StateDirectionSprites> mStateDirections = new List<StateDirectionSprites>();

    [Title("그림자")]
    [LabelText("그림자 (정면)")]
    [PropertyTooltip("가구 밑 바닥에 깔리는 그림자(FurnitureArt/Shadow, 아틀라스 FurnitureShadowAtlas). 비어 있으면 그림자가 없다.\n피벗은 가구 그림의 바닥 가운데와 같은 자리다.")]
    [SerializeField] private Sprite mShadowFront;
    [LabelText("그림자 (뒷면)")]
    [SerializeField] private Sprite mShadowBack;
    [LabelText("그림자 (오른쪽)")]
    [SerializeField] private Sprite mShadowSide;
    [LabelText("그림자 (왼쪽)")]
    [PropertyTooltip("빛 방향이 바뀌면 안 되므로 오른쪽 그림자를 뒤집어 쓰지 않는다. 비어 있으면 정면 그림자를 쓴다(다른 방향도 같다).")]
    [SerializeField] private Sprite mShadowSideLeft;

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
    public Sprite SideLeft => mSideLeft;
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

    // 정면이 아닌 방향의 그림. state = 지금 보여 줄 상태 그림(없으면 null). 그 방향의 그림이 없으면 null.
    // flipX: 왼쪽 옆면 그림이 따로 없어 오른쪽 옆면을 뒤집어 써야 하는지.
    public Sprite GetDirectional(CTable.eFurnitureDirection direction, int colorIndex, Sprite state, out bool flipX)
    {
        flipX = false;
        var set = FindStateDirection(state);
        switch (direction)
        {
            case CTable.eFurnitureDirection.Up:
                return Pick(set?.Back, GetBack(colorIndex));
            case CTable.eFurnitureDirection.Right:
                return Pick(set?.Side, GetSide(colorIndex));
            case CTable.eFurnitureDirection.Left:
                if (set != null && set.SideLeft != null)
                    return set.SideLeft;
                // 색별 옆면이 있으면 기본 색의 왼쪽 그림 대신 그 색을 뒤집어 쓴다.
                bool hasOwnSide = (set != null && set.Side != null) || GetSide(colorIndex) != mSide;
                if (!hasOwnSide && mSideLeft != null)
                    return mSideLeft;
                flipX = true;
                return Pick(set?.Side, GetSide(colorIndex));
            default:
                return null;
        }
    }

    // 안에 선 사람보다 앞에 겹쳐 그릴 부분. 정면은 사람이 가구 뒤에 서므로 없다.
    public Sprite GetFrontLayer(CTable.eFurnitureDirection direction)
    {
        switch (direction)
        {
            case CTable.eFurnitureDirection.Up: return mBackFrontLayer;
            case CTable.eFurnitureDirection.Right: return mSideFrontLayer;
            case CTable.eFurnitureDirection.Left: return mSideLeftFrontLayer;
            default: return null;
        }
    }

    // 가구 밑에 깔 그림자. 그 방향의 그림자가 없으면 정면 그림자, 그것도 없으면 null(그림자 없음).
    public Sprite GetShadow(CTable.eFurnitureDirection direction)
    {
        switch (direction)
        {
            case CTable.eFurnitureDirection.Up: return Pick(mShadowBack, mShadowFront);
            case CTable.eFurnitureDirection.Right: return Pick(mShadowSide, mShadowFront);
            case CTable.eFurnitureDirection.Left: return Pick(mShadowSideLeft, mShadowFront);
            default: return mShadowFront;
        }
    }

    private StateDirectionSprites FindStateDirection(Sprite state)
    {
        if (state == null || mStateDirections == null)
            return null;

        foreach (var set in mStateDirections)
        {
            if (set.State == state)
                return set;
        }
        return null;
    }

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
