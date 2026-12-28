using Extension;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 배치 모드에서 고른 가구 위에 뜨는 버튼 줄: [옮기기] [회전] [회수]. 가구를 들고 있는 동안에는 숨는다(그때는 UIPopupPlacementConfirm).
// 게임 화면 위쪽에 자리가 없으면 가구 아래에 놓인다.
public class UIPlacementFurnitureBar : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;
    private const float TARGET_GAP = 6f;
    private const float EDGE_GAP = 4f;

    [SerializeField] private RectTransform mRoot;
    [SerializeField] private UIActionButton mBtnMove;
    [SerializeField] private UIActionButton mBtnRotate;
    [SerializeField] private UIActionButton mBtnRetrieve;

    private RectTransform mArea;
    private Camera mCamera;
    private PlaceableObject mTarget;

    // area: 상단 바와 오른쪽 패널을 뺀 게임 화면 영역.
    public void Init(RectTransform area, Camera worldCamera)
    {
        mArea = area;
        mCamera = worldCamera;

        var placement = GameInstance.Model.Placement;
        placement.Selected.AsUnitObservable()
            .Merge(placement.IsPlacing.AsUnitObservable(), placement.IsEditMode.AsUnitObservable(), placement.IsDemolishMode.AsUnitObservable(),
                placement.InventoryVersion.AsUnitObservable(), Localize.OnChanged)
            .Subscribe(_ => Refresh())
            .AddTo(this);
        // 손님이 앉거나 빵을 굽기 시작하면 옮길 수 없게 되므로 떠 있는 동안 다시 본다.
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
    }

    private void LateUpdate()
    {
        if (mArea == null)
            return;

        // 화면을 옮겨 가구가 보이지 않으면 버튼도 숨긴다.
        bool isVisible = mTarget != null && mTarget.isActiveAndEnabled && TryPlace();
        if (mRoot.gameObject.activeSelf != isVisible)
            mRoot.gameObject.SetActive(isVisible);
    }

    private void Refresh()
    {
        var placement = GameInstance.Model.Placement;
        bool canShow = placement.IsEditMode.Value && !placement.IsPlacing.Value && !placement.IsDemolishMode.Value;
        mTarget = canShow ? placement.GetSelectedObject() : null;
        if (mTarget == null)
        {
            mRoot.gameObject.SetActive(false);
            return;
        }

        string moveReason = placement.GetMoveLockReason(mTarget);
        mBtnMove.Set(Localize.Get("Placement_BtnMove"), mTarget.BeginPickUp, moveReason);
        mBtnRotate.Set(Localize.Get(mTarget.OrientMode == CTable.eFurnitureOrientMode.FlipXOnly ? "Placement_GuideFlip" : "Placement_BtnRotate"), Rotate,
            mTarget.CanRotate ? moveReason : Localize.Get("Placement_CannotRotate"));
        mBtnRetrieve.Set(Localize.Get("Placement_Retrieve"), Retrieve, placement.GetRetrieveLockReason());
        LayoutRebuilder.ForceRebuildLayoutImmediate(mRoot);
    }

    private static void Rotate()
    {
        if (GameInstance.Model.Placement.RotateSelected())
            GameInstance.Sound.PlayUI(eUISound.Tap);
    }

    private static void Retrieve()
    {
        if (GameInstance.Model.Placement.RetrieveSelected())
            GameInstance.Sound.PlayUI(eUISound.Close);
    }

    // 가구 그림 바로 위 가운데. 가구가 게임 화면 밖이면 false.
    private bool TryPlace()
    {
        var bounds = mTarget.PictureBounds;
        Vector2 min = ToArea(bounds.min);
        Vector2 max = ToArea(bounds.max);
        Rect area = mArea.rect;
        if (max.x < area.xMin || min.x > area.xMax || max.y < area.yMin || min.y > area.yMax)
            return false;

        Vector2 size = mRoot.rect.size;
        float x = (min.x + max.x - size.x) * 0.5f;
        float y = max.y + TARGET_GAP;
        if (y + size.y > area.yMax - EDGE_GAP)
            y = min.y - TARGET_GAP - size.y;

        x = Mathf.Clamp(x, area.xMin + EDGE_GAP, Mathf.Max(area.xMin + EDGE_GAP, area.xMax - EDGE_GAP - size.x));
        y = Mathf.Clamp(y, area.yMin + EDGE_GAP, Mathf.Max(area.yMin + EDGE_GAP, area.yMax - EDGE_GAP - size.y));
        mRoot.localPosition = new Vector3(Mathf.Round(x + size.x * mRoot.pivot.x), Mathf.Round(y + size.y * mRoot.pivot.y), 0f);
        return true;
    }

    private Vector2 ToArea(Vector3 worldPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(worldPosition), null, out var local);
        return local;
    }
}
