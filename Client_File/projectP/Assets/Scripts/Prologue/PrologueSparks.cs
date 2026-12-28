using System.Collections.Generic;
using UnityEngine;

// 잠깐 튀었다 사라지는 작은 그림(단추를 걸 때의 금빛 도트, 픽업대를 내려놓을 때의 먼지).
public class PrologueSparks
{
    private const float PIXEL = 1f / 32f;

    private class Spark
    {
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Gravity;
        public float Seconds;
        public float Left;
    }

    private readonly Transform mParent;
    private readonly List<Spark> mSparks = new List<Spark>();

    public PrologueSparks(Transform parent) => mParent = parent;

    // position에서 둥글게 퍼진다. flatness가 작을수록 납작하게(바닥의 먼지) 퍼진다.
    public void Burst(Sprite sprite, Vector2 position, int count, float speed, float flatness, float gravity, float seconds, int order)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
            var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * flatness) * (speed * Random.Range(0.7f, 1.2f));
            Add(sprite, position, velocity, gravity, seconds * Random.Range(0.7f, 1f), order);
        }
    }

    public void Add(Sprite sprite, Vector2 position, Vector2 velocity, float gravity, float seconds, int order)
    {
        var renderer = new GameObject("Spark").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(mParent, false);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        var spark = new Spark { Renderer = renderer, Position = position, Velocity = velocity, Gravity = gravity, Seconds = seconds, Left = seconds };
        mSparks.Add(spark);
        Show(spark);
    }

    public void Tick(float dt)
    {
        for (int i = mSparks.Count - 1; i >= 0; i--)
        {
            var spark = mSparks[i];
            spark.Left -= dt;
            if (spark.Left <= 0f)
            {
                Object.Destroy(spark.Renderer.gameObject);
                mSparks.RemoveAt(i);
                continue;
            }

            spark.Velocity += Vector2.down * (spark.Gravity * dt);
            spark.Position += spark.Velocity * dt;
            Show(spark);
        }
    }

    // 그림의 왼쪽 아래 끝을 도트에 맞춘다. 기준점이 도트 반 칸에 있는 그림(3×3)도 깨지지 않는다.
    public static Vector3 Snap(Vector2 position, Sprite sprite)
    {
        var corner = position / PIXEL - sprite.pivot;
        return new Vector3(Mathf.Round(corner.x) + sprite.pivot.x, Mathf.Round(corner.y) + sprite.pivot.y, 0f) * PIXEL;
    }

    private static void Show(Spark spark)
    {
        spark.Renderer.transform.position = Snap(spark.Position, spark.Renderer.sprite);
        spark.Renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(spark.Left / spark.Seconds * 2f));
    }
}
