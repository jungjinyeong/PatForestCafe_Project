using System;
using CTable;
using Extension;
using TMPro;
using UnityEngine;

// 커피머신의 세기 한 줄("거품  없이 / 부드럽게 / 풍성하게"). 항목과 단계 이름은 DrinkStrength.csv.
public class UIStrengthRow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private UITabBar mLevels;

    private Action<int> mOnSelect;

    private void Awake() => mLevels.Init(index => mOnSelect?.Invoke(index + 1));

    // level, onSelect: 1~3.
    public void Set(DrinkStrengthRow row, int level, Action<int> onSelect)
    {
        mOnSelect = onSelect;
        mTextName.SetTextEx(row.Name);
        for (int i = 0; i < mLevels.Count; i++)
            mLevels.SetText(i, DrinkStrengthText.GetLevel(row, i + 1));
        mLevels.Mark(level - 1);
    }
}
