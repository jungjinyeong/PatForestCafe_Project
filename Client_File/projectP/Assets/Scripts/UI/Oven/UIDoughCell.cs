using UnityEngine;

// 개수 고르기에 줄지어 놓이는 반죽 하나. 고른 수까지는 반죽, 나머지는 빈 자리로 보인다.
public class UIDoughCell : MonoBehaviour
{
    [SerializeField] private GameObject mDough;
    [SerializeField] private GameObject mEmpty;

    public void Set(bool isFilled)
    {
        mDough.SetActive(isFilled);
        mEmpty.SetActive(!isFilled);
    }
}
