using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 게임 화면(월드)을 누른 것을 알아낸다. 누르는 동안 대상이 한 칸 내려가고, 짧게 누르면 대상이 반응하고, 가구를 길게 누르면 배치 모드로 들어간다.
// 배치 모드에서는 PlacementInputController가 대신 받는다. 무엇이 반응할지는 WorldPicker와 IWorldTarget이 정한다.
public class InputManager : MonoBehaviour, IManager
{
    // 누른 곳에서 이만큼(화면 픽셀) 넘게 끌면 누르기가 아니라 화면 옮기기로 본다.
    private const float TAP_MAX_MOVE_PIXELS = 8f;

    // UI가 아닌 곳을 누르고 있는 중인지. 끌었거나 길게 누르기가 끝나면 풀린다.
    private bool mIsPressing;
    private Vector2 mPressPosition;
    private float mPressTime;
    private IWorldTarget mPressedTarget;

    public void Init() { }

    private void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null || Camera.main == null)
            return;

        Vector2 position = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            EndPress();
            if (!IsPointerOverUI() && !GameInstance.Model.Placement.IsEditMode.Value)
                BeginPress(position);
        }
        if (!mIsPressing)
            return;

        if ((position - mPressPosition).sqrMagnitude > TAP_MAX_MOVE_PIXELS * TAP_MAX_MOVE_PIXELS)
        {
            EndPress();
            return;
        }

        bool isTap = pointer.press.wasReleasedThisFrame;
        if (!isTap && Time.unscaledTime - mPressTime < Balance.LongPress)
            return;

        EndPress();
        // 누르고 있는 사이 창이 열렸으면 무시한다.
        if (IsPointerOverUI())
            return;
        if (isTap)
            Tap(Camera.main.ScreenToWorldPoint(position));
        else
            LongPress(Camera.main.ScreenToWorldPoint(position));
    }

    private void BeginPress(Vector2 position)
    {
        mIsPressing = true;
        mPressPosition = position;
        mPressTime = Time.unscaledTime;
        mPressedTarget = WorldPicker.Pick(Camera.main.ScreenToWorldPoint(position));
        mPressedTarget?.SetPressed(true);
    }

    private void EndPress()
    {
        mIsPressing = false;
        mPressedTarget?.SetPressed(false);
        mPressedTarget = null;
    }

    private static void Tap(Vector2 worldPos)
    {
        var root = GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby);
        if (root == null)
            return;

        var target = WorldPicker.Pick(worldPos);
        if (target == null)
        {
            if (root.Overlay.IsAnyOpen)
                GameInstance.Sound.PlayUI(eUISound.Close);
            root.Overlay.CloseAll();
            return;
        }

        GameInstance.Sound.PlayUI(eUISound.Tap);
        if (!target.HandleTap() && !root.Overlay.ShowCard(target))
            root.Overlay.ShowBubble(target, target.GetBubbleText());
    }

    // 카페 층의 가구만 옮길 수 있다. 바닥·벽지·러그를 눌렀을 때는 아무 일도 하지 않는다.
    private static void LongPress(Vector2 worldPos)
    {
        if (!GameInstance.Model.Floor.IsCafeFloor(GameInstance.Model.Floor.ViewingFloor.Value))
            return;
        if (WorldPicker.Pick(worldPos) is FurnitureTarget target)
            LobbyNavigator.StartMove(target.Placeable);
    }

    private static bool IsPointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public void Subscribe() { }
    public void Clear() => EndPress();
    public void Destory() { }
}
