using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 똘이와 주고받은 문자 한 줄.
[Serializable]
public class ChatMessage
{
    public bool IsMine;
    public string Text;
}

// 태블릿의 똘이 문자. 문자를 보내면 그 칸에 바로 심고, 칸이 비거나 멈추면 똘이가 먼저 알려 준다. 최근 30개만 남긴다.
public class ChatModel : IModelBase
{
    public const int LOG_MAX = 30;
    private const float CHECK_INTERVAL = 2f;

    private readonly List<ChatMessage> mLog = new List<ChatMessage>();
    // 똘이가 이미 알려 준 (장소, 칸, 상태).
    private readonly HashSet<(eIngredientPlace place, int index, eFarmSlotState state)> mNotified =
        new HashSet<(eIngredientPlace place, int index, eFarmSlotState state)>();
    private float mCheckLeft;

    public IReadOnlyList<ChatMessage> Log => mLog;
    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init() { }

    // 새 게임의 첫인사.
    public void AddGreeting() => Add(false, Localize.Get("Chat_Greeting"));

    // 완성된 문장. 예: "밭 4번에 찻잎을 심어 줘"
    public static string GetRequestText(FarmSlotData slot, IngredientRow row)
    {
        if (slot == null || row == null)
            return string.Empty;
        string key = slot.Place == eIngredientPlace.Ranch ? "Chat_RequestRaise" : "Chat_RequestPlant";
        return Localize.Format(key, FarmModel.GetSlotName(slot), row.GrowerName);
    }

    // 같은 것이 자라는 칸이면 심지 않고 지금 상태를 답한다. 심었으면 true.
    public bool Send(FarmSlotData slot, IngredientRow row)
    {
        if (slot == null || row == null || !slot.IsUnlocked.Value)
            return false;

        if (slot.ItemTid.Value == row.Tid)
        {
            Add(true, Localize.Format("Chat_AskState", FarmModel.GetSlotName(slot)));
            Add(false, GetStateReply(slot, row));
            return false;
        }

        string request = GetRequestText(slot, row);
        if (!GameInstance.Model.Farm.TryPlant(slot, row.Tid))
            return false;

        Add(true, request);
        Add(false, Localize.Format("Chat_ReplyOk", row.GrowerName));
        mNotified.RemoveWhere(n => n.place == slot.Place && n.index == slot.Index);
        return true;
    }

    private static string GetStateReply(FarmSlotData slot, IngredientRow row)
    {
        switch (slot.State.Value)
        {
            case eFarmSlotState.Paused: return Localize.Get("Chat_ReplyFull");
            case eFarmSlotState.Ready: return Localize.Format("Chat_ReplyReady", row.GrowerName);
            default: return Localize.Format("Chat_ReplyGrowing", row.GrowerName);
        }
    }

    // 새로 비거나 멈춘 칸을 묶어서 한 번만 알려 준다.
    public void Tick(float dt)
    {
        mCheckLeft -= dt;
        if (mCheckLeft > 0f)
            return;
        mCheckLeft = CHECK_INTERVAL;

        foreach (var place in new[] { eIngredientPlace.Farm, eIngredientPlace.Ranch })
        {
            var slots = GameInstance.Model.Farm.GetSlots(place).Where(s => s.IsUnlocked.Value).ToList();
            foreach (var slot in slots)
                mNotified.RemoveWhere(n => n.place == place && n.index == slot.Index && n.state != slot.State.Value);

            Notify(place, eFarmSlotState.Empty, slots, "Chat_NoticeEmpty");
            Notify(place, eFarmSlotState.Paused, slots, "Chat_NoticeFull");
        }
    }

    private void Notify(eIngredientPlace place, eFarmSlotState state, List<FarmSlotData> slots, string key)
    {
        var targets = slots.Where(s => s.State.Value == state && !mNotified.Contains((place, s.Index, state))).ToList();
        if (targets.Count == 0)
            return;

        foreach (var slot in targets)
            mNotified.Add((place, slot.Index, state));
        Add(false, Localize.Format(key, FarmModel.GetPlaceName(place), string.Join(", ", targets.Select(s => s.Index))));
    }

    private void Add(bool isMine, string text)
    {
        mLog.Add(new ChatMessage { IsMine = isMine, Text = text });
        if (mLog.Count > LOG_MAX)
            mLog.RemoveRange(0, mLog.Count - LOG_MAX);
        mChanged.OnNext(Unit.Default);
    }

    public void WriteSave(SaveData data)
    {
        data.ChatLog.AddRange(mLog);
        foreach (var n in mNotified)
            data.ChatNotified.Add(new ChatNotifiedSaveEntry { Place = (int)n.place, Index = n.index, State = (int)n.state });
    }

    public void ReadSave(SaveData data)
    {
        mLog.Clear();
        mLog.AddRange(data.ChatLog.Skip(Math.Max(0, data.ChatLog.Count - LOG_MAX)));
        foreach (var entry in data.ChatNotified)
            mNotified.Add(((eIngredientPlace)entry.Place, entry.Index, (eFarmSlotState)entry.State));
    }

    public void Dispose()
    {
        mLog.Clear();
        mNotified.Clear();
        mChanged.Dispose();
    }
}
