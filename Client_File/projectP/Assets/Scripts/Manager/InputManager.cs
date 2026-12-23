using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour, IManager
{
    // 누른 곳에서 이만큼(화면 픽셀) 넘게 끌었다 떼면 클릭이 아니라 드래그(로비 카메라 이동)로 본다.
    private const float CLICK_MAX_MOVE_PIXELS = 8f;

    private int mInteractableLayerMask;
    // 월드 클릭은 뗄 때 처리한다(누른 채 끌면 카메라 이동). 누른 위치와, UI가 아닌 곳을 눌렀는지.
    private bool mHasWorldPress;
    private Vector2 mPressScreenPos;

    public void Init()
    {
        // CharNpc는 "Character" 레이어, Intaraction_DessertStand는 가구(PlaceableObject와 같은 GameObject에 붙는
        // 월드 오브젝트)라 "Furniture" 레이어에 있다. 둘 다 감지하려면 마스크에 둘 다 포함해야 한다
        // (PlaceableObject.OnPointerDown은 배치 모드 전용이라 레이어 제한 없이 OverlapPoint를 쓴다 — 그건 그대로 둬도 됨).
        mInteractableLayerMask = LayerMask.GetMask("Character", "Furniture");
    }

    private void Update()
    {
        if(Camera.main == null) return;

        var pointer = Pointer.current;
        if (pointer == null) return;

        Vector2 screenPos = pointer.position.ReadValue();

        // UI(HUD 버튼·팝업)를 누른 탭이 뒤의 월드 오브젝트(손님·진열대)까지 누르지 않게 한다.
        // Physics2D.OverlapPoint는 UI를 감지하지 못하므로 누를 때 먼저 걸러야 한다.
        if (pointer.press.wasPressedThisFrame)
        {
            mHasWorldPress = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            mPressScreenPos = screenPos;
            // 한 프레임 안에 눌렀다 뗀 빠른 클릭은 아래에서 바로 처리한다.
            if (!pointer.press.wasReleasedThisFrame)
                return;
        }

        if (!pointer.press.wasReleasedThisFrame || !mHasWorldPress) return;
        mHasWorldPress = false;

        // 끌었다 뗀 것(카메라 드래그 이동)은 클릭이 아니다.
        if ((screenPos - mPressScreenPos).sqrMagnitude > CLICK_MAX_MOVE_PIXELS * CLICK_MAX_MOVE_PIXELS) return;

        // 누른 사이 팝업이 열렸으면(다른 입력) 무시한다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector2 worldPos = Camera.main.ScreenToWorldPoint(screenPos);

        var col = Physics2D.OverlapPoint(worldPos, mInteractableLayerMask);
        if (col is BoxCollider2D boxCollider2D)
        {
            // 손님 클릭: 지금은 키오스크 이벤트(말풍선) 중인 손님만 반응한다(CharNpc.OnClicked).
            var npc = boxCollider2D.GetComponentInParent<CharNpc>();

            if (npc != null)
            {
                // 영업 중에도 배치 모드를 켤 수 있으므로, 배치 모드여도 가구를 들고 있지 않고 철거 모드가 아니면 손님 클릭을 받는다.
                var placement = GameInstance.Model.Placement;
                bool isBusyEditing = placement.IsEditMode.Value && (placement.IsPlacing.Value || placement.IsDemolishMode.Value);
                if (!isBusyEditing)
                    npc.OnClicked();
                return;
            }

            var dessertStand = boxCollider2D.GetComponentInParent<Intaraction_DessertStand>();
            if (dessertStand != null)
            {
                // 가구 배치 모드 중에는 같은 콜라이더를 PlaceableObject가 드래그 시작 판정에 쓰므로,
                // 여기서 팝업까지 열면 탭 하나에 두 입력이 동시에 반응하게 된다 — 배치 모드일 때는 건너뛴다.
                if (GameInstance.Model.Placement.IsEditMode.Value)
                    return;

                GameInstance.UI.Open<UIPopupDessertSelect, UIPopupDessertSelect.Param>(eUIType.PopupDessertSelect,
                    new UIPopupDessertSelect.Param() { dessertStand = dessertStand });
                return;
            }

            // 오븐: 누르면 오븐 제작 화면. 배치 모드에서는 진열대와 같은 이유로 건너뛴다(같은 콜라이더로 가구를 집음).
            var oven = boxCollider2D.GetComponentInParent<Intaraction_Oven>();
            if (oven != null && !GameInstance.Model.Placement.IsEditMode.Value)
            {
                oven.OpenProduction();
                return;
            }

            // 레시피 연구대·우편함(배달 화면): 오븐과 같은 규칙(배치 모드에서는 건너뜀).
            if (GameInstance.Model.Placement.IsEditMode.Value)
                return;

            var recipeLab = boxCollider2D.GetComponentInParent<Intaraction_RecipeLab>();
            if (recipeLab != null)
            {
                recipeLab.OpenRecipeLab();
                return;
            }

            var machine = boxCollider2D.GetComponentInParent<Intaraction_ProcessingMachine>();
            if (machine != null)
            {
                machine.Operate();
                return;
            }

            var mailbox = boxCollider2D.GetComponentInParent<Intaraction_Mailbox>();
            if (mailbox != null)
                mailbox.OpenDelivery();
        }
    }

    public void Clear()
    {
    }

    public void Subscribe()
    {
    }

    public void Destory()
    {
    }
}
