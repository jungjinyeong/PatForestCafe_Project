using UniRx;

public abstract class UIHUDBase : UIBase
{
    public virtual void Init()
    {
        Localize.OnChanged
            .Subscribe(_ => OnLanguageChanged())
            .AddTo(this);
    }

    // 언어가 바뀌면 불린다. 코드로 쓴 텍스트(row.Name 등)를 다시 그려야 하는 HUD가 override한다.
    protected virtual void OnLanguageChanged() { }
}
