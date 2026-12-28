using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;

// 저장 이름을 적는 창. 저장 선택 화면 안에서 새로 시작할 때와 이름을 바꿀 때 쓴다.
// Enter는 확인, Esc는 취소. 비워 두면 확인할 수 없다.
public class UISaveNameDialog : MonoBehaviour
{
    private const int MAX_LENGTH = 12;

    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TMP_InputField mInput;
    [SerializeField] private UIActionButton mBtnOk;
    [SerializeField] private UIActionButton mBtnCancel;

    private string mOkText;
    private Action<string> mOnOk;

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Init()
    {
        mInput.characterLimit = MAX_LENGTH;
        mInput.onValueChanged.AsObservable().Subscribe(_ => RefreshOk()).AddTo(this);
        mInput.onSubmit.AsObservable().Subscribe(_ => Submit()).AddTo(this);
        gameObject.SetActive(false);
    }

    public void Open(string title, string okText, string initialName, Action<string> onOk)
    {
        mOkText = okText;
        mOnOk = onOk;
        gameObject.SetActive(true);
        mTextTitle.SetTextEx(title);
        mBtnCancel.Set(Localize.Get("Common_Cancel"), Close);
        mInput.SetTextWithoutNotify(initialName);
        RefreshOk();
        mInput.Select();
        mInput.ActivateInputField();
    }

    public void Close() => gameObject.SetActive(false);

    private void RefreshOk() => mBtnOk.Set(mOkText, string.IsNullOrWhiteSpace(mInput.text) ? null : Submit);

    private void Submit()
    {
        string value = mInput.text.Trim();
        if (value.Length == 0)
            return;

        Close();
        mOnOk?.Invoke(value);
    }
}
