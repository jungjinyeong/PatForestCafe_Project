using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 커서를 올린 대상에 흰 테두리를 두르고 그림 아래에 이름표를 단다. 누를 수 있는 것에만 나타난다.
public class UIWorldHover : MonoBehaviour
{
    private const float PICK_SECONDS = 0.05f;
    // 그림 아래 끝과 이름표 사이 간격. 그림 바로 아래에 있는 진행 막대를 가리지 않을 만큼 띄운다.
    private const float TAG_GAP = 10f;

    [SerializeField] private RectTransform mTag;
    [SerializeField] private TextMeshProUGUI mTextName;
    [Tooltip("테두리에 쓰는 재질(셰이더 World/SpriteOutline).")]
    [SerializeField] private Material mOutlineMaterial;

    private RectTransform mArea;
    private Camera mCamera;
    private WorldOutline mOutline;
    private IWorldTarget mTarget;
    private float mPickLeft;

    private bool IsTargetAlive => mTarget != null && mTarget.TargetTransform != null && mTarget.TargetTransform.gameObject.activeInHierarchy;

    public bool IsShowing(IWorldTarget target) => mTarget == target;

    // area: 상단 바와 오른쪽 패널을 뺀 게임 화면 영역.
    public void Init(RectTransform area, Camera worldCamera)
    {
        mArea = area;
        mCamera = worldCamera;
        mTag.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (mCamera == null)
            return;

        mPickLeft -= Time.unscaledDeltaTime;
        if (mPickLeft <= 0f)
        {
            mPickLeft = PICK_SECONDS;
            mTarget = Pick();
        }

        var target = IsTargetAlive ? mTarget : null;
        if (mOutline == null)
            mOutline = WorldOutline.Create(mOutlineMaterial);
        mOutline.Show(target?.TargetRenderer);
        // 이름이 늘 보이는 대상(밭·목장 칸)은 이름을 주지 않는다. 테두리만 두른다.
        string text = target?.TargetName;
        bool hasName = !string.IsNullOrEmpty(text);
        mTag.gameObject.SetActive(hasName);
        if (hasName)
            PlaceTag(target, text);
    }

    private void OnDisable()
    {
        mTarget = null;
        if (mOutline != null)
            mOutline.Show(null);
        mTag.gameObject.SetActive(false);
    }

    // 배치 모드에서는 가구를 집는 방식이 달라 표시하지 않는다.
    private IWorldTarget Pick()
    {
        if (Pointer.current == null || EventSystem.current == null || EventSystem.current.IsPointerOverGameObject() || GameInstance.Model.Placement.IsEditMode.Value)
            return null;

        Vector2 pointer = Pointer.current.position.ReadValue();
        return RectTransformUtility.RectangleContainsScreenPoint(mArea, pointer, null) ? WorldPicker.Pick(mCamera.ScreenToWorldPoint(pointer)) : null;
    }

    private void PlaceTag(IWorldTarget target, string text)
    {
        if (mTextName.text != text)
        {
            mTextName.SetTextEx(text);
            LayoutRebuilder.ForceRebuildLayoutImmediate(mTag);
        }

        var bounds = target.TargetBounds;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.min.y, 0f)), null, out var local);

        // 이름표 왼쪽 아래 모서리의 자리. 게임 화면 밖으로 나가지 않게 한다.
        Vector2 size = mTag.rect.size;
        Rect area = mArea.rect;
        float x = Mathf.Clamp(local.x - size.x * 0.5f, area.xMin, area.xMax - size.x);
        float y = Mathf.Clamp(local.y - TAG_GAP - size.y, area.yMin, area.yMax - size.y);
        mTag.localPosition = new Vector3(Mathf.Round(x + size.x * mTag.pivot.x), Mathf.Round(y + size.y * mTag.pivot.y), 0f);
    }
}
