using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 프롤로그에서 쓰는 키보드·마우스 입력을 읽는다. 무엇을 할지는 PrologueDirector가 정한다.
public class PrologueInput
{
    private static readonly Vector2Int[] DIRECTIONS = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    // 지금 따르는 방향. 두 키를 같이 누르면 나중에 누른 쪽이다.
    private Vector2Int mDirection;

    public bool IsInteractPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
    public bool IsSkipPressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    // 대사를 넘긴다: Space, Enter, 클릭.
    public bool IsNextPressed => IsInteractPressed || IsClicked
        || (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame));
    // 꾹 누르고 있는지.
    public bool IsHolding => (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) || (Mouse.current != null && Mouse.current.leftButton.isPressed);
    public Vector2 PointerPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

    private static bool IsClicked => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
        && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());

    // isSideways = 좌우만 읽는다(옆에서 본 거리).
    public Vector2Int ReadDirection(bool isSideways)
    {
        if (Keyboard.current == null)
            return Vector2Int.zero;

        if (!IsHeld(mDirection) || (isSideways && mDirection.y != 0))
            mDirection = Vector2Int.zero;
        foreach (var direction in DIRECTIONS)
        {
            if (isSideways && direction.y != 0)
                continue;
            if (WasPressed(direction) || (mDirection == Vector2Int.zero && IsHeld(direction)))
                mDirection = direction;
        }
        return mDirection;
    }

    // 이번 프레임에 누른 월드 위치. UI 위를 눌렀으면 false.
    public bool TryGetPress(Camera camera, out Vector2 worldPosition)
    {
        worldPosition = Vector2.zero;
        if (!IsClicked)
            return false;

        worldPosition = camera.ScreenToWorldPoint(PointerPosition);
        return true;
    }

    private static bool IsHeld(Vector2Int direction)
    {
        if (direction == Vector2Int.zero)
            return false;
        var (arrow, letter) = GetKeys(direction);
        return Keyboard.current[arrow].isPressed || Keyboard.current[letter].isPressed;
    }

    private static bool WasPressed(Vector2Int direction)
    {
        var (arrow, letter) = GetKeys(direction);
        return Keyboard.current[arrow].wasPressedThisFrame || Keyboard.current[letter].wasPressedThisFrame;
    }

    private static (Key arrow, Key letter) GetKeys(Vector2Int direction)
    {
        if (direction == Vector2Int.up)
            return (Key.UpArrow, Key.W);
        if (direction == Vector2Int.down)
            return (Key.DownArrow, Key.S);
        return direction == Vector2Int.left ? (Key.LeftArrow, Key.A) : (Key.RightArrow, Key.D);
    }
}
