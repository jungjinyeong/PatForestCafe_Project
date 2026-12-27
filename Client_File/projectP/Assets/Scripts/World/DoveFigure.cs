using System;
using UniRx;
using UnityEngine;

// 둘기가 물고 나는 짐.
public enum eDoveCargo
{
    None,
    Letter,
    Box,
}

public enum eDoveMood
{
    Idle,   // 서 있다가 가끔 고개를 끄덕인다
    Nod,
    Hop,
    Sad,
}

// 배달 둘기 한 마리. 날기·앉기 그림과 물고 있는 짐을 함께 움직인다. 그림은 모두 오른쪽을 보고 있어 왼쪽을 볼 때 뒤집는다.
public class DoveFigure
{
    // 앉았을 때 발에서 몸 가운데까지(칸).
    private const float CENTER_HEIGHT = 12f;
    private const float WING_FRAMES_PER_SECOND = 9f;
    private const float NOD_INTERVAL = 3.2f;
    private const float NOD_SECONDS = 0.18f;
    private const float HOP_HEIGHT = 4f;
    private const float HOP_SPEED = 9f;
    private static readonly string[] WINGS = { "up", "mid", "down", "mid" };
    // 날갯짓에 따라 몸이 오르내리는 칸.
    private static readonly int[] WING_HEIGHTS = { -1, 0, 1, 0 };

    private readonly DovePart mBody;
    private readonly DovePart mCargo;
    private readonly float mUnit;

    public DovePart Body => mBody;

    public DoveFigure(DovePart body, DovePart cargo, float unit)
    {
        mBody = body;
        mCargo = cargo;
        mUnit = unit;
    }

    // 발을 디딜 자리에 내려앉으려면 날아가야 하는 몸 가운데 자리.
    public Vector2 CenterOn(Vector2 foot) => foot + new Vector2(0f, CENTER_HEIGHT * mUnit);

    // 월드에서만: 마스크 안에서만 보이게 한다(창밖을 지나가는 둘기).
    public void SetVisibleInsideMask()
    {
        mBody.Renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        mCargo.Renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }

    public void Hide()
    {
        mBody.Hide();
        mCargo.Hide();
    }

    // isFar: 창밖이나 멀리 있을 때의 작은 그림.
    public void Fly(Vector2 center, float time, bool isLeft, eDoveCargo cargo, bool isFar)
    {
        int frame = (int)(time * WING_FRAMES_PER_SECOND) % WINGS.Length;
        int scale = isFar ? 1 : 2;
        var position = center + new Vector2(0f, WING_HEIGHTS[frame] * (scale - 1) * mUnit);
        mBody.Show((isFar ? "dove_far_" : "dove_") + WINGS[frame], position, isLeft);

        if (cargo == eDoveCargo.None)
        {
            mCargo.Hide();
            return;
        }
        var sprite = GameIcons.Get((isFar ? "dove_far_carry_" : "dove_carry_") + (cargo == eDoveCargo.Box ? "box" : "letter"));
        if (sprite == null)
            return;
        // 짐 그림 위쪽의 끈이 부리 아래에 닿는다.
        var offset = new Vector2((isLeft ? -2f : 2f) * scale, -4f * scale - sprite.rect.height * 0.5f);
        mCargo.Show(sprite, position + offset * mUnit);
    }

    public void Sit(Vector2 foot, float time, bool isLeft, eDoveMood mood)
    {
        bool isNod = mood == eDoveMood.Nod || (mood == eDoveMood.Idle && Mathf.Repeat(time, NOD_INTERVAL) < NOD_SECONDS);
        float hop = mood == eDoveMood.Hop ? Mathf.Round(Mathf.Max(0f, Mathf.Sin(time * HOP_SPEED)) * HOP_HEIGHT) : 0f;
        mBody.Show(mood == eDoveMood.Sad ? "dove_sad" : isNod ? "dove_nod" : "dove_stand", CenterOn(foot) + new Vector2(0f, hop * mUnit), isLeft);
        mCargo.Hide();
    }

    public IObservable<Unit> SitFor(Vector2 foot, float seconds, bool isLeft, eDoveMood mood) =>
        RxTween.Run(seconds, progress => Sit(foot, progress * seconds, isLeft, mood));

    // 점들을 부드럽게 잇는 길을 따라 난다. ease는 진행률을 바꾼다(내려앉을 때 느리게, 떠날 때 빠르게).
    public IObservable<Unit> FlyAlong(Vector2[] path, float seconds, eDoveCargo cargo, Func<float, float> ease = null, bool isFar = false) =>
        RxTween.Run(seconds, progress =>
        {
            var position = GetPoint(path, ease != null ? ease(progress) : progress, out bool isLeft);
            Fly(position, progress * seconds, isLeft, cargo, isFar);
        });

    public static float EaseOut(float progress) => 1f - Mathf.Pow(1f - progress, 3f);

    public static float EaseIn(float progress) => progress * progress;

    // 위로 볼록하게 휘는 길. height는 가장 높이 뜨는 만큼.
    public static Vector2[] CreateArc(Vector2 from, Vector2 to, float height) => new[]
    {
        from,
        Vector2.Lerp(from, to, 0.35f) + new Vector2(0f, height),
        Vector2.Lerp(from, to, 0.75f) + new Vector2(0f, height * 0.7f),
        to,
    };

    // Catmull-Rom.
    private static Vector2 GetPoint(Vector2[] path, float progress, out bool isLeft)
    {
        int last = path.Length - 1;
        int index = Mathf.Clamp((int)(progress * last), 0, last - 1);
        float t = progress * last - index;
        Vector2 a = path[Mathf.Max(0, index - 1)], b = path[index], c = path[index + 1], d = path[Mathf.Min(last, index + 2)];
        isLeft = c.x < b.x;
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
    }
}
