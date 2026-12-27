using UnityEngine;

// 월드의 둘기가 말할 때 말풍선이 붙는 대상. 콜라이더가 없어 누를 수는 없다.
public class DoveSpeaker : MonoBehaviour, IWorldTarget
{
    // 말풍선은 캐릭터 그림 위쪽의 빈칸만큼 내려 붙는데, 둘기 그림에는 빈칸이 없어 그만큼 더한다.
    private const float HEAD_SPACE = 7f * WorldMotion.DOT;

    private SpriteRenderer mRenderer;

    public Transform TargetTransform => this != null ? transform : null;
    public string TargetName => null;
    public SpriteRenderer TargetRenderer => mRenderer;
    public bool HasClaim => false;

    public Bounds TargetBounds
    {
        get
        {
            var bounds = mRenderer.bounds;
            bounds.max += new Vector3(0f, HEAD_SPACE, 0f);
            return bounds;
        }
    }

    public void Init(SpriteRenderer body) => mRenderer = body;

    public void SetPressed(bool isPressed) { }
    public bool HandleTap() => false;
    public bool BuildCard(WorldCardContent card) => false;
    public string GetBubbleText() => null;
    public WorldCardButton GetBubbleButton() => null;
}
