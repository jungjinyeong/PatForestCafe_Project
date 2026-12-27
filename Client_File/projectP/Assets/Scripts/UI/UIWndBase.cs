using System;
using System.Collections.Generic;

using UnityEngine;

using UniRx;
using Extension;
using Sirenix.OdinInspector;

public abstract class UIWndBase : UIBase
{
    [SerializeField, ShowIf(nameof(IsPopup))] private UIButtonEx mBtnClose;
    [SerializeField, ShowIf(nameof(IsPopup))] private UIButtonEx mBtnBgClose;
    [Tooltip("열릴 때 아래에서 살짝 올라오는 부분(뒤의 어두운 바탕은 뺀다). 비우면 바로 나타난다.")]
    [SerializeField, ShowIf(nameof(IsPopup))] private RectTransform mRiseRoot;

    private readonly SerialDisposable mRising = new SerialDisposable();
    private Vector2 mRisePosition;

    private bool IsPopup => UIManager.GetLayerType(GetUIType()) == eUILayerType.Popup;

    protected UIManager UIMgr => GameInstance.UI;

    public abstract eUIType GetUIType();

    public virtual void Init()
    {
        if(mBtnClose != null)
            mBtnClose.OnSubscribeOnClick(SelfClose).AddTo(this);
        if(mBtnBgClose != null)
            mBtnBgClose.OnSubscribeOnClick(SelfClose).AddTo(this);
        if (mRiseRoot != null)
            mRisePosition = mRiseRoot.anchoredPosition;
        mRising.AddTo(this);

        Localize.OnChanged
            .Where(_ => gameObject.activeInHierarchy)
            .Subscribe(_ => OnLanguageChanged())
            .AddTo(this);
    }

    // 열려 있는 동안 언어가 바뀌면 불린다. 코드로 쓴 텍스트(row.Name 등)를 다시 그려야 하는 창이 override한다.
    // (UITextEx로 붙인 텍스트는 스스로 바뀐다. 닫혀 있던 창은 다음 Open에서 새 언어로 그려진다.)
    protected virtual void OnLanguageChanged() { }

    public virtual void Destroy() { }

    public virtual void Open()
    {
        Active();
        if (mRiseRoot != null)
            mRising.Disposable = UIMotion.RiseCard(offset => mRiseRoot.anchoredPosition = mRisePosition + new Vector2(0f, offset)).Subscribe();
    }

    public void Close()
    {
        Deative();
    }

    protected void SelfClose()
    {
        GameInstance.Sound.PlayUI(eUISound.Close);
        UIMgr.Close(GetUIType());
    }

}