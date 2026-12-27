using UnityEngine;

// 목장 동물이 제자리 둘레를 조금씩 돌아다니는 움직임. 걷다가 서서 쉬기를 되풀이한다.
// 그림만 움직이는 연출이라 생산과 수확에는 영향이 없다.
public class AnimalWander
{
    // 제자리에서 벗어나는 거리(유닛). 옆 칸의 동물과 겹치지 않고 울타리를 넘지 않는 만큼이다.
    private static readonly Vector2 RANGE = new Vector2(1f, 0.5f);
    private const float REST_MIN_SECONDS = 1.5f;
    private const float REST_MAX_SECONDS = 4f;

    private readonly Transform mTransform;
    private readonly Vector3 mHome;
    // 도트 한 칸에 맞추기 전의 자리(제자리 기준).
    private Vector2 mOffset;
    private Vector2 mGoal;
    private float mRestLeft;

    // 동물 그림은 왼쪽을 보고 있다.
    public bool IsFacingRight { get; private set; }

    public AnimalWander(Transform transform)
    {
        mTransform = transform;
        mHome = transform.localPosition;
        // 여러 마리가 한꺼번에 움직이기 시작하지 않게 한다.
        mRestLeft = Random.Range(0f, REST_MAX_SECONDS);
    }

    // 매 프레임 부른다. 부르지 않는 동안에는 그 자리에 서 있는다.
    public void Move(float speed)
    {
        if (mRestLeft > 0f)
        {
            mRestLeft -= Time.deltaTime;
            if (mRestLeft <= 0f)
                PickGoal();
            return;
        }

        mOffset = Vector2.MoveTowards(mOffset, mGoal, speed * Time.deltaTime);
        Place();
        if (mOffset == mGoal)
            mRestLeft = Random.Range(REST_MIN_SECONDS, REST_MAX_SECONDS);
    }

    public void ReturnHome()
    {
        IsFacingRight = false;
        if (mOffset == Vector2.zero)
            return;
        mOffset = Vector2.zero;
        mGoal = Vector2.zero;
        Place();
    }

    private void PickGoal()
    {
        mGoal = new Vector2(Random.Range(-RANGE.x, RANGE.x), Random.Range(-RANGE.y, RANGE.y));
        IsFacingRight = mGoal.x > mOffset.x;
    }

    private void Place()
    {
        var snapped = new Vector3(Mathf.Round(mOffset.x / WorldMotion.DOT), Mathf.Round(mOffset.y / WorldMotion.DOT), 0f) * WorldMotion.DOT;
        mTransform.localPosition = mHome + snapped;
    }
}
