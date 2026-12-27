using CTable;
using UniRx;
using UnityEngine;

// 책장 — 배운 레시피(음료·빵)가 많을수록 책이 차고, 누르면 책장 메뉴가 열린다.
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Bookcase : MonoBehaviour, IFurnitureStateSprite, IPlacedBehaviour, IFurnitureTap
{
    [Tooltip("덜 찬 책장 그림. 빈 책장부터 차는 순서대로. 가득 찬 그림은 아트 설정(FurnitureVisualData)의 그림을 쓴다.")]
    [SerializeField] private Sprite[] mFillSprites;

    private readonly SerialDisposable mSubscription = new SerialDisposable();
    private PlaceableObject mPlaceable;
    // 지금 찬 정도. -1이면 아직 놓이지 않았다.
    private int mFill = -1;

    // 가득 찼거나 아직 놓이지 않았으면 null → PlaceableObject는 아트 설정 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mFill >= 0 && mFill < mFillSprites.Length ? mFillSprites[mFill] : null;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void OnDestroy() => mSubscription.Dispose();

    public void OnPlaced(int placementId) =>
        mSubscription.Disposable = GameInstance.Model.RecipeBook.Discovered.AsUnitObservable().StartWith(Unit.Default).Subscribe(_ => Refresh());

    public void OnRemoved(int placementId)
    {
        mFill = -1;
        mSubscription.Disposable = null;
    }

    public bool HandleTap()
    {
        LobbyNavigator.OpenPanel(eSideMenu.Book);
        return true;
    }

    // 하나라도 배웠으면 한 칸은 찬다.
    private void Refresh()
    {
        int total = GameInstance.Table.GetTable<DrinkRow>().All.Count + GameInstance.Table.GetTable<DessertRow>().All.Count;
        int known = GameInstance.Model.RecipeBook.GetDiscoveredTids().Count;
        mFill = Mathf.CeilToInt(known / (float)Mathf.Max(1, total) * mFillSprites.Length);
        mPlaceable.RefreshOrientationSprite();
    }
}
