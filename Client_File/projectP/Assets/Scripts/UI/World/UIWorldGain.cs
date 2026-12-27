using System.Collections.Generic;
using CTable;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 재료를 얻었을 때의 연출: 얻은 자리에서 "+2"가 떠오르고, 재료 그림이 포물선으로 날아가 창고 아이콘을 튕긴다.
// 얻는 일은 시설과 밭이 스스로 하고, 여기서는 지금 보이는 층에서 일어난 것만 그린다.
public class UIWorldGain : MonoBehaviour
{
    private const float TEXT_SECONDS = 0.7f;
    private const int TEXT_STEPS = 8;
    private const float TEXT_RISE = 16f;
    // 그림 위 끝에서 글자까지.
    private const float TEXT_GAP = 10f;

    private const float FLY_SECONDS = 0.52f;
    private const int FLY_STEPS = 12;
    private const float FLY_HEIGHT = 40f;

    private const float BOUNCE_SECONDS = 0.2f;
    private const float BOUNCE_HEIGHT = 3f;

    [SerializeField] private Image mIconTemplate;
    [SerializeField] private UIWorldGainText mTextTemplate;
    [Tooltip("재료 그림이 날아가는 곳(오른쪽 창고 아이콘).")]
    [SerializeField] private RectTransform mGoal;

    private readonly Stack<Image> mIconPool = new Stack<Image>();
    private readonly Stack<UIWorldGainText> mTextPool = new Stack<UIWorldGainText>();
    private readonly SerialDisposable mBouncing = new SerialDisposable();
    private RectTransform mRect;
    private RectTransform mArea;
    private Camera mCamera;
    private Vector2 mGoalPosition;

    public void Init(RectTransform area, Camera worldCamera)
    {
        mRect = (RectTransform)transform;
        mArea = area;
        mCamera = worldCamera;
        mGoalPosition = mGoal.anchoredPosition;
        mIconTemplate.gameObject.SetActive(false);
        mTextTemplate.gameObject.SetActive(false);
        mBouncing.AddTo(this);

        var model = GameInstance.Model;
        model.Farm.Harvested.Subscribe(h => ShowFromSlot(h.slot, h.tid, h.count)).AddTo(this);
        model.Kitchen.Produced.Subscribe(p => ShowFromKitchen(p.facility, p.tid, p.count)).AddTo(this);
        model.Oven.Baked.Subscribe(b => ShowFromPlacement(b.oven.PlacementId, b.tid, b.count)).AddTo(this);
    }

    private void ShowFromSlot(FarmSlotData slot, int tid, int count)
    {
        var floor = GameInstance.Model.Floor;
        if (floor.GetFloorType(floor.ViewingFloor.Value) != (slot.Place == eIngredientPlace.Ranch ? eFloorType.Ranch : eFloorType.Farm))
            return;
        foreach (var view in FarmPlaceView.Active)
        {
            if (view.Place == slot.Place)
                Show(view.GetSlotBounds(slot.Index), tid, count);
        }
    }

    private void ShowFromKitchen(KitchenFacilityData facility, int tid, int count)
    {
        var placement = GameInstance.Model.Placement;
        foreach (int placementId in placement.GetPlacementIds(eFurnitureType.ProcessingMachine))
        {
            if (placement.GetRecord(placementId)?.Tid == facility.Row.FurnitureTid)
                ShowFromPlacement(placementId, tid, count);
        }
    }

    private void ShowFromPlacement(int placementId, int tid, int count)
    {
        if (GameInstance.Model.Placement.GetFloorOf(placementId) != GameInstance.Model.Floor.ViewingFloor.Value)
            return;
        var placeable = PlaceableObject.FindByPlacementId(placementId);
        if (placeable != null)
            Show(placeable.PictureBounds, tid, count);
    }

    // bounds: 얻은 대상의 그림 영역(월드).
    private void Show(Bounds bounds, int tid, int count)
    {
        var sprite = GameInstance.Model.Storage.GetIcon(tid);
        Vector2 screen = mCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, 0f));
        if (sprite == null || !isActiveAndEnabled || !RectTransformUtility.RectangleContainsScreenPoint(mArea, screen, null))
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(mRect, screen, null, out var top);
        RaiseText(top, count);
        FlyIcon(top, sprite);
    }

    private void RaiseText(Vector2 top, int count)
    {
        var label = mTextPool.Count > 0 ? mTextPool.Pop() : Instantiate(mTextTemplate, mTextTemplate.transform.parent);
        label.gameObject.SetActive(true);
        label.Set("+" + count);
        RxTween.RunSteps(TEXT_SECONDS, TEXT_STEPS, step => Place(label.transform, top + new Vector2(0f, TEXT_GAP + TEXT_RISE * step)))
            .Subscribe(_ =>
            {
                label.gameObject.SetActive(false);
                mTextPool.Push(label);
            })
            .AddTo(this);
    }

    private void FlyIcon(Vector2 start, Sprite sprite)
    {
        var icon = mIconPool.Count > 0 ? mIconPool.Pop() : Instantiate(mIconTemplate, mIconTemplate.transform.parent);
        icon.gameObject.SetActive(true);
        icon.sprite = sprite;
        icon.SetNativeSize();

        Vector2 goal = mRect.InverseTransformPoint(mGoal.TransformPoint(mGoal.rect.center));
        RxTween.RunSteps(FLY_SECONDS, FLY_STEPS, step => Place(icon.transform, Vector2.Lerp(start, goal, step) + new Vector2(0f, Mathf.Sin(step * Mathf.PI) * FLY_HEIGHT)))
            .Subscribe(_ =>
            {
                icon.gameObject.SetActive(false);
                mIconPool.Push(icon);
                Bounce();
            })
            .AddTo(this);
    }

    // 닿은 순간 튀어 올랐다가 제자리로 돌아온다.
    private void Bounce()
    {
        mBouncing.Disposable = RxTween.RunSteps(BOUNCE_SECONDS, 3, step => mGoal.anchoredPosition = mGoalPosition + new Vector2(0f, Mathf.Round(BOUNCE_HEIGHT * (1f - step))))
            .Subscribe();
    }

    private static void Place(Transform target, Vector2 position) => target.localPosition = new Vector3(Mathf.Round(position.x), Mathf.Round(position.y), 0f);
}
