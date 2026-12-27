using TMPro;
using UnityEngine;

// 얻은 수("+2"). 도트 글꼴에는 외곽선을 넣을 수 없어, 같은 글자를 네 방향으로 한 칸씩 어긋나게 겹쳐 테두리를 만든다.
public class UIWorldGainText : MonoBehaviour
{
    [Tooltip("테두리 네 장과 맨 앞의 글자.")]
    [SerializeField] private TextMeshProUGUI[] mTexts;

    public void Set(string text)
    {
        foreach (var label in mTexts)
            label.text = text;
    }
}
