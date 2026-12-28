using System;
using TMPro;
using UniRx;
using UnityEngine;
using Extension;

// 범용 확인 팝업(프리팹 UI_Popup_Confirm). 제목·본문·버튼 문구와 확인 콜백을 Param으로 받는다. 제목이 없으면 본문만 보인다.
// 취소/✕/배경 클릭은 아무것도 하지 않고 닫는다.
public class UIPopupConfirm : UIWndBase, IUIParam<UIPopupConfirm.Param>
{
    public struct Param
    {
        public string Title;
        public string Message;
        public string OkText;       // 비면 "확인"
        public string CancelText;   // 비면 "취소"
        public Action OnOk;
        // 상단 바와 오른쪽 패널이 없는 화면에서 연다. 어두운 바탕이 화면을 모두 덮고 창은 화면 가운데에 온다.
        public bool IsFullScreen;
    }

    // 바탕과 창이 놓이는 영역은 상단 바와 오른쪽 패널을 뺀 로비 화면에 맞춰 두었다.
    [SerializeField] private RectTransform mBackground;
    [SerializeField] private RectTransform mArea;
    [SerializeField] private RectTransform mPanel;
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI mTextMessage;
    [SerializeField] private UIButtonEx mBtnOk;
    [SerializeField] private TextMeshProUGUI mTextOk;
    [SerializeField] private UIButtonEx mBtnCancel;
    [SerializeField] private TextMeshProUGUI mTextCancel;

    private Action mOnOk;
    private (Vector2 min, Vector2 max) mLobbyOffset;
    private Vector2 mLobbyAreaPosition;

    public override eUIType GetUIType() => eUIType.PopupConfirm;

    public override void Init()
    {
        base.Init();

        mLobbyOffset = (mBackground.offsetMin, mBackground.offsetMax);
        mLobbyAreaPosition = mArea.anchoredPosition;
        mBtnOk.OnSubscribeOnClick(OnClickOk).AddTo(this);
        mBtnCancel.OnSubscribeOnClick(SelfClose).AddTo(this);
    }

    public void Set(Param param)
    {
        mOnOk = param.OnOk;
        mBackground.offsetMin = param.IsFullScreen ? Vector2.zero : mLobbyOffset.min;
        mBackground.offsetMax = param.IsFullScreen ? Vector2.zero : mLobbyOffset.max;
        // 영역은 열릴 때 올라오는 동작이 움직이므로, 화면 가운데로는 그 안의 창을 옮긴다.
        mPanel.anchoredPosition = param.IsFullScreen ? -mLobbyAreaPosition : Vector2.zero;
        mTextTitle.SetTextEx(param.Title);
        mTextTitle.gameObject.SetActive(!string.IsNullOrEmpty(param.Title));
        mTextMessage.SetTextEx(param.Message);
        mTextOk.SetTextEx(string.IsNullOrEmpty(param.OkText) ? Localize.Get("Common_Confirm") : param.OkText);
        mTextCancel.SetTextEx(string.IsNullOrEmpty(param.CancelText) ? Localize.Get("Common_Cancel") : param.CancelText);
    }

    private void OnClickOk()
    {
        var onOk = mOnOk;
        mOnOk = null;
        SelfClose();
        onOk?.Invoke();
    }
}
