using System.Collections.Generic;
using UnityEngine;

// 첫날 아침 카페에 흩어진 낙엽. 나고가 걸으면 밀리고 꼬리로 휙 날리며, 화덕 가까이 가면 빨려 들어간다.
// 거리와 속도는 도트(1칸 = 32도트)로 적는다.
public class PrologueLeaves
{
    private const float PIXEL = 1f / 32f;
    private const float PUSH_RADIUS = 18f * PIXEL;
    private const float PUSH_RATE = 1.15f;
    private const float PUSH_OUTWARD = 18f * PIXEL;
    private const float PUSH_TO_OVEN = 12f * PIXEL;
    private const float SWEEP_RADIUS = 96f * PIXEL;
    private const float SWEEP_SPEED_MIN = 170f * PIXEL;
    private const float SWEEP_SPEED_MAX = 260f * PIXEL;
    // 앞쪽으로 치는 각도의 코사인(좌우 약 65도).
    private const float SWEEP_FRONT = 0.4f;
    private const float PULL_RADIUS = 62f * PIXEL;
    private const float PULL_SPEED = 120f * PIXEL;
    private const float BURN_RADIUS = 16f * PIXEL;
    private const float FRICTION_PER_SECOND = 0.03f;
    private const float BOUNCE = 0.45f;
    // 막힌 곳에 부딪힌 잎을 화덕 쪽으로 빼내는 빠르기.
    private const float FREE_SPEED = 60f * PIXEL;
    // 마지막 몇 장은 저절로 화덕으로 간다.
    private const int HOMING_COUNT = 4;
    // 오래 걸리면 저절로 가는 장수를 조금씩 늘려, 어떻게 움직여도 끝나게 한다.
    private const float HELP_AFTER_SECONDS = 40f;
    private const float HELP_SECONDS_PER_LEAF = 3f;
    private const float HOMING_SPEED = 90f * PIXEL;
    // 처음 흩어지는 자리: 화덕에서의 거리와 나고에게서 떨어지는 거리.
    private const float SCATTER_MIN = 72f * PIXEL;
    private const float SCATTER_MAX = 210f * PIXEL;
    private const float SCATTER_FROM_NAGO = 26f * PIXEL;
    private const float SCATTER_GAP = 12f * PIXEL;
    private const int SCATTER_TRIES = 4000;

    private class Leaf
    {
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Seed;
    }

    private readonly PrologueRoom mRoom;
    private readonly List<Leaf> mLeaves = new List<Leaf>();
    private float mTime;

    public int Count => mLeaves.Count;

    public PrologueLeaves(PrologueRoom room, Transform parent, Sprite[] sprites, int count, Vector2 nagoPosition)
    {
        mRoom = room;
        for (int i = 0; i < SCATTER_TRIES && mLeaves.Count < count; i++)
        {
            var position = room.OvenMouth + Random.insideUnitCircle * SCATTER_MAX;
            float distance = Vector2.Distance(position, room.OvenMouth);
            // 여러 번 해도 자리가 없으면 잎끼리 겹쳐도 놓는다.
            bool isCrowded = i < SCATTER_TRIES / 2 && mLeaves.Exists(l => Vector2.Distance(l.Position, position) < SCATTER_GAP);
            if (!room.IsLeafFloor(position) || distance < SCATTER_MIN || isCrowded || Vector2.Distance(position, nagoPosition) < SCATTER_FROM_NAGO || !room.CanStand(position))
                continue;

            var leaf = new GameObject("Leaf").AddComponent<SpriteRenderer>();
            leaf.transform.SetParent(parent, false);
            leaf.sprite = sprites[mLeaves.Count % sprites.Length];
            leaf.sortingOrder = PrologueRoom.ORDER_FLOOR;
            leaf.flipX = Random.value < 0.5f;
            mLeaves.Add(new Leaf { Renderer = leaf, Position = position, Seed = Random.value * 10f });
        }
        Show();
    }

    // 가장 가까운 잎. 남은 잎이 화면 밖에만 있을 때 알려 준다.
    public bool TryGetNearest(Vector2 position, out Vector2 nearest)
    {
        nearest = default;
        float best = float.MaxValue;
        foreach (var leaf in mLeaves)
        {
            float distance = (leaf.Position - position).sqrMagnitude;
            if (distance >= best)
                continue;
            best = distance;
            nearest = leaf.Position;
        }
        return mLeaves.Count > 0;
    }

    // 걸어가며 앞쪽 잎을 민다. velocity = 나고의 빠르기(칸/초).
    public void Push(Vector2 foot, Vector2 velocity)
    {
        if (velocity == Vector2.zero)
            return;
        foreach (var leaf in mLeaves)
        {
            var offset = leaf.Position - foot;
            if (offset.magnitude > PUSH_RADIUS || Vector2.Dot(offset, velocity) < 0f)
                continue;
            leaf.Velocity = velocity * PUSH_RATE + offset.normalized * PUSH_OUTWARD + GetDirectionToOven(leaf.Position) * PUSH_TO_OVEN;
        }
    }

    // 마우스로 휘두를 때 볼 방향: 꼬리가 닿는 잎 가운데 화덕 쪽으로 날리기 가장 좋은 잎.
    public bool TryGetSweepDirection(Vector2 foot, out Vector2 direction)
    {
        direction = default;
        float best = float.MinValue;
        foreach (var leaf in mLeaves)
        {
            var offset = leaf.Position - foot;
            if (offset.magnitude > SWEEP_RADIUS)
                continue;
            float score = Vector2.Dot(offset.normalized, GetDirectionToOven(leaf.Position));
            if (score <= best)
                continue;
            best = score;
            direction = offset.normalized;
        }
        return best > float.MinValue;
    }

    // 꼬리로 앞쪽 잎을 날린다. 가까운 잎일수록 세게 날아간다.
    public void Sweep(Vector2 foot, Vector2 direction)
    {
        foreach (var leaf in mLeaves)
        {
            var offset = leaf.Position - foot;
            float distance = offset.magnitude;
            if (distance > SWEEP_RADIUS || (distance > PUSH_RADIUS && Vector2.Dot(offset / distance, direction) < SWEEP_FRONT))
                continue;
            float speed = Mathf.Lerp(SWEEP_SPEED_MAX, SWEEP_SPEED_MIN, distance / SWEEP_RADIUS);
            leaf.Velocity = (direction * 2f + offset.normalized + GetDirectionToOven(leaf.Position) * 0.5f).normalized * speed;
        }
    }

    // 이번에 화덕에 들어간 잎의 수를 돌려준다.
    public int Tick(float dt)
    {
        mTime += dt;
        float friction = Mathf.Pow(FRICTION_PER_SECOND, dt);
        bool isHoming = mLeaves.Count <= HOMING_COUNT + Mathf.Max(0f, mTime - HELP_AFTER_SECONDS) / HELP_SECONDS_PER_LEAF;
        int burned = 0;
        for (int i = mLeaves.Count - 1; i >= 0; i--)
        {
            var leaf = mLeaves[i];
            float distance = Vector2.Distance(leaf.Position, mRoom.OvenMouth);
            if (distance <= BURN_RADIUS)
            {
                Object.Destroy(leaf.Renderer.gameObject);
                mLeaves.RemoveAt(i);
                burned++;
                continue;
            }

            if (distance <= PULL_RADIUS)
            {
                // 화덕 모서리에 걸리지 않게 가구를 보지 않고 곧장 들어간다.
                leaf.Velocity = (mRoom.OvenMouth - leaf.Position).normalized * PULL_SPEED;
                leaf.Position += leaf.Velocity * dt;
                continue;
            }

            if (isHoming)
                leaf.Velocity = GetDirectionToOven(leaf.Position) * HOMING_SPEED;
            else
                leaf.Velocity *= friction;
            Move(leaf, dt);
        }
        Show();
        return burned;
    }

    // 벽과 가구에 튕긴다. 막혔으면 화덕으로 가는 길 쪽으로 조금 빼낸다.
    private void Move(Leaf leaf, float dt)
    {
        var step = leaf.Velocity * dt;
        bool isBlocked = false;
        if (mRoom.IsLeafFloor(leaf.Position + new Vector2(step.x, 0f)))
            leaf.Position.x += step.x;
        else
        {
            leaf.Velocity.x *= -BOUNCE;
            isBlocked = true;
        }
        if (mRoom.IsLeafFloor(leaf.Position + new Vector2(0f, step.y)))
            leaf.Position.y += step.y;
        else
        {
            leaf.Velocity.y *= -BOUNCE;
            isBlocked = true;
        }
        if (isBlocked)
            leaf.Velocity += GetDirectionToOven(leaf.Position) * FREE_SPEED;
    }

    private Vector2 GetDirectionToOven(Vector2 position) => (mRoom.GetNextToOven(position) - position).normalized;

    // 도트에 맞춰 그리고, 날아가는 동안 살짝 떠오른다.
    private void Show()
    {
        foreach (var leaf in mLeaves)
        {
            float lift = Mathf.Min(6f * PIXEL, leaf.Velocity.magnitude * 0.03f) * (0.6f + 0.4f * Mathf.Sin(mTime * 14f + leaf.Seed));
            var position = leaf.Position + Vector2.up * lift;
            leaf.Renderer.transform.position = new Vector3(Mathf.Round(position.x / PIXEL) * PIXEL, Mathf.Round(position.y / PIXEL) * PIXEL, 0f);
        }
    }
}
