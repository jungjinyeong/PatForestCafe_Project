using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 글자와 할 일이 상황에 따라 바뀌는 버튼. 꺼 두더라도 누르면 까닭을 알려 줄 수 있다.
// 빠르게 두 번 눌러도 한 번만 처리한다(구매·수락·제작이 두 번 되지 않게).
public class UIActionButton : MonoBehaviour
{
    // 이 시간 안의 다음 누름은 무시한다. 누른 뒤 목록이 밀려 다른 버튼이 커서 아래로 올 수 있어 모든 버튼이 함께 쓴다.
    private const float DOUBLE_PRESS_SECONDS = 0.3f;
    private static float sLastPressedAt = float.NegativeInfinity;

    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private TextMeshProUGUI mText;
    [Tooltip("켜져 있을 때의 바탕(없으면 버튼 그림 그대로).")]
    [SerializeField] private GameObject mBgOn;
    [Tooltip("꺼져 있을 때의 바탕.")]
    [SerializeField] private GameObject mBgOff;
    [SerializeField] private Color mColorOn = new Color32(0xFF, 0xF8, 0xE8, 0xFF);
    [SerializeField] private Color mColorOff = new Color32(0x9A, 0x86, 0x72, 0xFF);

    private Action mOnClick;
    private string mReason;
    private bool mIsOn;

    private void Awake() => mButton.OnSubscribeOnClick(OnClick).AddTo(this);

    // reason: 지금 누를 수 없는 까닭. null이면 누를 수 있다.
    public void Set(string text, Action onClick, string reason = null)
    {
        mText.SetTextEx(text);
        mOnClick = onClick;
        mReason = reason;
        mIsOn = reason == null && onClick != null;
        mBgOn.SetActiveEx(mIsOn);
        mBgOff.SetActiveEx(!mIsOn);
        mText.color = mIsOn ? mColorOn : mColorOff;
    }

    private void OnClick()
    {
        if (!mIsOn)
        {
            if (!string.IsNullOrEmpty(mReason))
                GameInstance.Model.Alert.ShowRefusal(mReason);
            return;
        }

        float elapsed = Time.unscaledTime - sLastPressedAt;
        if (elapsed >= 0f && elapsed < DOUBLE_PRESS_SECONDS)
            return;

        sLastPressedAt = Time.unscaledTime;
        mOnClick();
    }
}
