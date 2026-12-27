using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 글자 아래 밑줄로 고른 것을 보여 주는 탭 줄.
public class UITabBar : MonoBehaviour
{
    [SerializeField] private UIButtonEx[] mButtons;
    [SerializeField] private TextMeshProUGUI[] mTexts;
    [SerializeField] private GameObject[] mSelectedMarks;
    [SerializeField] private Color mColorOn = new Color32(0x3B, 0x24, 0x18, 0xFF);
    [SerializeField] private Color mColorOff = new Color32(0xB0, 0x8C, 0x66, 0xFF);

    private Action<int> mOnSelect;

    public int Selected { get; private set; }

    public void Init(Action<int> onSelect)
    {
        mOnSelect = onSelect;
        for (int i = 0; i < mButtons.Length; i++)
        {
            int index = i;
            mButtons[i].OnSubscribeOnClick(() => Select(index)).AddTo(this);
        }
        Mark(0);
    }

    public void Select(int index)
    {
        Mark(index);
        mOnSelect?.Invoke(index);
    }

    // 알리지 않고 표시만 바꾼다(창을 열 때).
    public void Mark(int index)
    {
        Selected = index;
        for (int i = 0; i < mButtons.Length; i++)
        {
            mTexts[i].color = i == index ? mColorOn : mColorOff;
            mSelectedMarks[i].SetActive(i == index);
        }
    }

    public int Count => mButtons.Length;

    public void SetText(int index, string text) => mTexts[index].SetTextEx(text);

    // 쓰지 않는 탭을 숨긴다.
    public void SetVisible(int index, bool isVisible) => mButtons[index].gameObject.SetActive(isVisible);
}
