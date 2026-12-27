using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면 위쪽에 잠깐 뜨는 한 줄 안내. 새 안내가 오면 바로 바뀐다. 할 수 없는 까닭이면 낮은 소리가 난다.
public class UIToast : MonoBehaviour
{
    [SerializeField] private GameObject mRoot;
    [SerializeField] private TextMeshProUGUI mText;
    [SerializeField] private float mShowSeconds = 2.2f;

    private float mCloseTime;

    public void Init()
    {
        mRoot.SetActive(false);
        GameInstance.Model.Alert.Toasted.Subscribe(toast => Show(toast.text, toast.isRefusal)).AddTo(this);
    }

    private void Update()
    {
        if (mRoot.activeSelf && Time.unscaledTime >= mCloseTime)
            mRoot.SetActive(false);
    }

    private void Show(string text, bool isRefusal)
    {
        if (string.IsNullOrEmpty(text))
            return;
        if (isRefusal)
            GameInstance.Sound.PlayUI(eUISound.Refuse);
        mText.SetTextEx(text);
        mRoot.SetActive(true);
        mCloseTime = Time.unscaledTime + mShowSeconds;
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)mRoot.transform);
    }
}
