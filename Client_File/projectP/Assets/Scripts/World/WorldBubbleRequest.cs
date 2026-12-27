using UniRx;

// 월드 대상이 스스로 말풍선을 띄워 달라는 요청. 화면 쪽(UIWorldOverlay)이 받아 보여 준다.
public readonly struct WorldBubbleRequest
{
    public readonly IWorldTarget Target;
    public readonly string Text;

    private WorldBubbleRequest(IWorldTarget target, string text)
    {
        Target = target;
        Text = text;
    }

    public static void Send(IWorldTarget target, string text) => MessageBroker.Default.Publish(new WorldBubbleRequest(target, text));
}
