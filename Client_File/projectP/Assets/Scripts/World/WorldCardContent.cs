using System;
using System.Collections.Generic;
using UnityEngine;

public enum eCardButtonStyle
{
    Main,       // 진한 바탕. 한 줄을 다 쓴다
    Normal,     // 밝은 바탕. 한 줄에 두 개씩 놓인다
}

public class WorldCardButton
{
    public string Text;
    public eCardButtonStyle Style;
    // 값이 있으면 꺼진 버튼이다. 누르면 이 이유를 보여 준다(빈 문자열이면 아무 일도 없다).
    public string DisabledReason;
    public Action OnClick;
}

// 카드 안에서 고르는 항목(가공 시설의 [만들 것]).
public class WorldCardOption
{
    public Sprite Icon;
    public string Name;
    public string Detail;
    public bool IsSelected;
    public Action OnClick;
}

// 카드 안에서 올리고 내리는 값(가공 시설의 [목표]).
public class WorldCardStepper
{
    public string Text;
    public Action OnDecrease;
    public Action OnIncrease;
}

public class WorldCardLine
{
    public string Label;
    public string Value;
    // 누르면 가는 곳이 있는 줄(부족한 재료 → 창고의 그 재료).
    public Action OnClick;
}

// 월드 카드 한 장의 내용. 순서는 고정이다: 이름, 상태 1줄, 정보 최대 3줄, 버튼 최대 2개, 옮기기, 커스텀.
// 카드가 열려 있는 동안 계속 다시 채우므로 대상은 지금 상태만 보고 채우면 된다.
public class WorldCardContent
{
    private const int MAX_LINES = 3;
    private const int MAX_BUTTONS = 2;

    public string Title;
    public string Status;
    // 멈춰서 할 일이 있는 상태면 상태 줄을 강조한다.
    public bool IsWarning;
    // 0~1이면 막대를 보여 준다. 음수면 숨긴다.
    public float Progress;
    public readonly List<WorldCardLine> Lines = new List<WorldCardLine>();
    public readonly List<WorldCardButton> Buttons = new List<WorldCardButton>();
    // 스킨을 고르는 시설이면 [커스텀] 버튼이 붙는다.
    public Action OnCustom;
    // 버튼을 눌러 펼친 목록이나 수량 조절. 없으면 비어 있다.
    public readonly List<WorldCardOption> Options = new List<WorldCardOption>();
    public WorldCardStepper Stepper;

    public void Clear()
    {
        Title = string.Empty;
        Status = string.Empty;
        IsWarning = false;
        Progress = -1f;
        Lines.Clear();
        Buttons.Clear();
        OnCustom = null;
        Options.Clear();
        Stepper = null;
    }

    public void AddLine(string label, string value, Action onClick = null)
    {
        if (Lines.Count < MAX_LINES)
            Lines.Add(new WorldCardLine { Label = label, Value = value, OnClick = onClick });
    }

    public void AddButton(string text, Action onClick, eCardButtonStyle style = eCardButtonStyle.Normal, string disabledReason = null)
    {
        if (Buttons.Count < MAX_BUTTONS)
            Buttons.Add(new WorldCardButton { Text = text, OnClick = onClick, Style = style, DisabledReason = disabledReason });
    }

    // [옮기기]는 버튼 최대 개수에 넣지 않는다. 다른 버튼을 모두 넣은 뒤에 부른다.
    public void AddMoveButton(Action onClick, string disabledReason) =>
        Buttons.Add(new WorldCardButton { Text = Localize.Get("Card_BtnMove"), OnClick = onClick, Style = eCardButtonStyle.Normal, DisabledReason = disabledReason });
}
