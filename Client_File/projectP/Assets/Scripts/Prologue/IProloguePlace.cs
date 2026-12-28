using System.Collections.Generic;
using UnityEngine;

// 프롤로그 캐릭터가 서 있는 곳(밤거리 PrologueStreet, 카페 안 PrologueRoom). 걸을 수 있는 자리와 그리는 순서를 알려 준다.
public interface IProloguePlace
{
    // 카메라가 이 밖으로 나가지 않게 하는 범위.
    Bounds Bounds { get; }
    // 캐릭터를 그릴 재질. null이면 프리팹에 있는 재질을 쓴다.
    Material ActorMaterial { get; }

    bool CanStand(Vector2 position);
    List<Vector2> FindPath(Vector2 from, Vector2 to);
    // 발이 y에 있는 그림의 그리는 순서.
    int GetOrder(float y);
}
