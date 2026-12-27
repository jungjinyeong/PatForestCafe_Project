using Extension;
using TMPro;
using UnityEngine;

// 문자 한 줄. 똘이의 말은 왼쪽, 내가 보낸 말은 오른쪽 말풍선에 쓴다.
public class UIChatBubble : MonoBehaviour
{
    [SerializeField] private GameObject mTheirRoot;
    [SerializeField] private TextMeshProUGUI mTextTheir;
    [SerializeField] private GameObject mMyRoot;
    [SerializeField] private TextMeshProUGUI mTextMy;

    public void Set(ChatMessage message)
    {
        mTheirRoot.SetActive(!message.IsMine);
        mMyRoot.SetActive(message.IsMine);
        (message.IsMine ? mTextMy : mTextTheir).SetTextEx(message.Text);
    }
}
