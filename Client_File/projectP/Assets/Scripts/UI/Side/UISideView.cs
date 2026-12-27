using Extension;
using UnityEngine;

// 오른쪽 패널에 들어가는 메뉴 하나. 보이는 동안 값이 바뀌면 곧바로 따라 바뀐다.
public abstract class UISideView : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;

    // 제자리. 처음 움직일 때 잰다(꺼진 채로 Init되는 화면이 있어 Awake를 쓰지 않는다).
    private Vector2? mPosition;

    // UISidePanel.Init()에서 한 번 부른다.
    public virtual void Init() => this.RepeatWhileActive(REFRESH_SECONDS, Refresh);

    public virtual void Open()
    {
        gameObject.SetActive(true);
        Refresh();
    }

    public virtual void Close()
    {
        SetOffset(0f);
        gameObject.SetActive(false);
    }

    // 열릴 때 아래에서 올라오는 동안 제자리에서 벗어난 높이.
    public void SetOffset(float offset)
    {
        var rect = (RectTransform)transform;
        mPosition ??= rect.anchoredPosition;
        rect.anchoredPosition = mPosition.Value + new Vector2(0f, offset);
    }

    protected abstract void Refresh();
}
