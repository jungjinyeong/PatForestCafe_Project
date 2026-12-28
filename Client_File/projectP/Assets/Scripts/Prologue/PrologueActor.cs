using System;
using System.Collections.Generic;
using UnityEngine;

public enum eProloguePose
{
    Idle,
    Joy,
    Sleep,
    Sit,
}

// 프롤로그에 나오는 캐릭터(나고, 쥐, 토끼). 네 방향으로 걷고, 서 있거나 기뻐하거나 자거나 앉는다.
// 게임 시간이 멈춰 있으므로 PrologueDirector가 실제 시간을 넘겨 움직인다. 오브젝트의 위치가 발이다.
public class PrologueActor : MonoBehaviour
{
    [Serializable]
    private class Clip
    {
        public Sprite[] Frames;
        public float FrameSeconds = 0.125f;
    }

    private const float ARRIVE_DISTANCE = 0.001f;
    private const float PIXEL = 1f / 32f;
    // 꼬리를 휘두를 때 몸을 돌리는 시간.
    private const float SPIN_SECONDS = 0.24f;

    // 그림은 오른쪽을 본다.
    [SerializeField] private SpriteRenderer mRenderer;
    [Tooltip("머리에 이거나 손에 든 물건.")]
    [SerializeField] private SpriteRenderer mItem;
    [Tooltip("발에서 머리 끝까지. 말풍선 꼬리와 머리에 인 물건의 아래 끝이 여기에 온다.")]
    [SerializeField] private float mHeadHeight = 1.2f;
    [SerializeField] private Clip mIdle;
    [SerializeField] private Clip mWalk;
    [SerializeField] private Clip mJoy;
    [SerializeField] private Clip mSleep;
    [Tooltip("앉는 캐릭터만 넣는다.")]
    [SerializeField] private Clip mSit;

    private IProloguePlace mPlace;
    // 프리팹에 있던 재질.
    private Material mOriginMaterial;
    // 머리 끝에서 물건 아래 끝까지. 손에 든 물건이면 보는 쪽으로 뒤집힌다.
    private Vector2 mItemOffset;
    private bool mIsItemInHand;
    private readonly Queue<Vector2> mPath = new Queue<Vector2>();
    private eProloguePose mPose;
    private Clip mPlaying;
    private float mFrameTime;
    private float mPathSpeed;
    private float mSpinLeft;
    private bool mIsFacingLeft;
    // 이번 프레임에 걸은 거리.
    private Vector2 mMoved;

    public Vector2 Position => transform.position;
    public Vector2 HeadPosition => Position + Vector2.up * (mHeadHeight + Lift);
    // 물건의 아래 끝.
    public Vector2 ItemPosition => HeadPosition + new Vector2(mIsItemInHand && mIsFacingLeft ? -mItemOffset.x : mItemOffset.x, mItemOffset.y);
    // 의자에 앉거나 뛰어내릴 때 그림을 발 자리보다 이만큼(칸) 올려 그린다.
    public float Lift { get; set; }
    public Bounds PictureBounds => mRenderer.bounds;
    // 마지막으로 걷거나 본 방향.
    public Vector2 Direction { get; private set; } = Vector2.right;
    public bool IsOnPath => mPath.Count > 0;
    // 이번 프레임에 걸은 빠르기(칸/초).
    public Vector2 Velocity { get; private set; }

    public void Init(IProloguePlace place, Vector2 position)
    {
        if (mOriginMaterial == null)
            mOriginMaterial = mRenderer.sharedMaterial;
        mRenderer.sharedMaterial = place.ActorMaterial != null ? place.ActorMaterial : mOriginMaterial;

        mPlace = place;
        transform.position = position;
        gameObject.SetActive(true);
        mPath.Clear();
        mPose = eProloguePose.Idle;
        Lift = 0f;
        SetItem(null, Vector2.zero);
        Tick(0f);
    }

    // 말풍선 화면은 닫힌 뒤에도 나고를 기억하므로, 거리를 놓아 주어야 그 그림이 메모리에서 내려간다.
    private void OnDestroy() => mPlace = null;

    public void SetPose(eProloguePose pose) => mPose = pose;

    // 그 자리까지 가구를 피해 걸어간다(칸 가운데에 선다).
    public void WalkTo(Vector2 target, float speed)
    {
        mPath.Clear();
        mPathSpeed = speed;
        foreach (var point in mPlace.FindPath(Position, target))
            mPath.Enqueue(point);
    }

    // 길을 찾지 않고 곧장 간다(출입구 문턱을 넘을 때, 자리에 맞춰 설 때).
    public void AddPoint(Vector2 point) => mPath.Enqueue(point);

    public void GoStraight(Vector2 point, float speed)
    {
        mPath.Clear();
        mPathSpeed = speed;
        mPath.Enqueue(point);
    }

    public void SetPathSpeed(float speed) => mPathSpeed = speed;

    public void Stop() => mPath.Clear();

    // 방향키로 걷는다. 가던 길은 잊는다.
    public void Step(Vector2Int direction, float speed, float dt)
    {
        mPath.Clear();
        SetDirection(direction);
        var next = Position + (Vector2)direction * (speed * dt);
        if (!mPlace.CanStand(next))
            return;
        mMoved += next - Position;
        transform.position = next;
    }

    public void Face(Vector2 point) => SetDirection(new Vector2(Mathf.Sign(point.x - Position.x), 0f));

    // 그쪽을 본다. 위아래로 볼 때는 그림의 좌우를 그대로 둔다.
    public void SetDirection(Vector2 direction)
    {
        Direction = direction;
        if (Mathf.Abs(direction.x) > 0.0001f)
            mIsFacingLeft = direction.x < 0f;
    }

    // 제자리에서 한 바퀴 돈다.
    public void Spin() => mSpinLeft = SPIN_SECONDS;

    // offset은 머리 끝에서 물건 아래 끝까지. isInHand면 보는 쪽 손에 든다. sprite가 null이면 내려놓는다.
    public void SetItem(Sprite sprite, Vector2 offset, bool isInHand = false)
    {
        mItem.sprite = sprite;
        mItem.gameObject.SetActive(sprite != null);
        mItemOffset = offset;
        mIsItemInHand = isInHand;
        PlaceItem();
    }

    // 물건 그림의 기준점과 상관없이 아래 가운데를 맞춘다.
    private void PlaceItem()
    {
        var sprite = mItem.sprite;
        if (sprite == null)
            return;
        var bottom = ItemPosition - Position;
        mItem.transform.localPosition = new Vector3(bottom.x + (sprite.pivot.x - sprite.rect.width * 0.5f) * PIXEL, bottom.y + sprite.pivot.y * PIXEL, 0f);
    }

    public void Tick(float dt)
    {
        if (mPath.Count > 0)
            FollowPath(mPathSpeed * dt);

        Animate(mMoved != Vector2.zero ? mWalk : GetPoseClip(), dt);
        Velocity = dt > 0f ? mMoved / dt : Vector2.zero;
        mMoved = Vector2.zero;

        mSpinLeft = Mathf.Max(0f, mSpinLeft - dt);
        bool isTurned = mSpinLeft > SPIN_SECONDS / 3f && mSpinLeft < SPIN_SECONDS * 2f / 3f || mSpinLeft > SPIN_SECONDS * 0.9f;
        mRenderer.flipX = mIsFacingLeft != isTurned;

        int order = mPlace.GetOrder(Position.y);
        mRenderer.sortingOrder = order;
        mItem.sortingOrder = order + 1;
        PlaceItem();
    }

    private Clip GetPoseClip()
    {
        switch (mPose)
        {
            case eProloguePose.Joy: return mJoy;
            case eProloguePose.Sleep: return mSleep;
            case eProloguePose.Sit: return mSit;
            default: return mIdle;
        }
    }

    // 비스듬히 걷지 않도록 한 번에 한 축만 움직인다. 덜 벗어난 축부터 맞추면 지금 칸을 벗어나지 않아 벽을 스치지 않는다.
    private void FollowPath(float step)
    {
        var target = mPath.Peek();
        var position = Position;
        var delta = target - position;
        bool isXFirst = Mathf.Abs(delta.x) > ARRIVE_DISTANCE
            && (Mathf.Abs(delta.y) <= ARRIVE_DISTANCE || Mathf.Abs(delta.x) <= Mathf.Abs(delta.y));
        if (isXFirst)
            position.x = Mathf.MoveTowards(position.x, target.x, step);
        else
            position.y = Mathf.MoveTowards(position.y, target.y, step);

        mMoved += position - Position;
        if (mMoved != Vector2.zero)
            SetDirection(isXFirst ? new Vector2(Mathf.Sign(delta.x), 0f) : new Vector2(0f, Mathf.Sign(delta.y)));
        transform.position = position;

        if ((target - position).sqrMagnitude <= ARRIVE_DISTANCE * ARRIVE_DISTANCE)
            mPath.Dequeue();
    }

    private void Animate(Clip clip, float dt)
    {
        if (clip != mPlaying)
        {
            mPlaying = clip;
            mFrameTime = 0f;
        }
        mRenderer.sprite = clip.Frames[(int)(mFrameTime / clip.FrameSeconds) % clip.Frames.Length];
        mFrameTime += dt;
    }

    private void LateUpdate()
    {
        // 그림만 도트에 맞춘다. 발 위치는 그대로 둔다.
        var position = transform.position;
        var snapped = new Vector3(Mathf.Round(position.x / PIXEL) * PIXEL, Mathf.Round(position.y / PIXEL) * PIXEL, position.z);
        mRenderer.transform.localPosition = snapped - position + GetPictureOffset();
    }

    // 그림 칸의 아래 끝이 발에 오게 한다. 뛰는 그림은 칸 안에서 떠 있다.
    private Vector3 GetPictureOffset() =>
        new Vector3(0f, mRenderer.sprite.pivot.y * PIXEL + Lift, 0f);
}
