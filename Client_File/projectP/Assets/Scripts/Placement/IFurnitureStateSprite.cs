using UnityEngine;

// 게임 상태에 따라 그림이 바뀌는 가구(키오스크 켜짐/꺼짐, 출입구 열림/닫힘, 우편함 빈/주문 있음).
// PlaceableObject와 같은 오브젝트에 붙이면, PlaceableObject가 그림을 칠할 때 CurrentSprite를 아트 설정 그림보다 먼저 쓴다.
// 돌려 놓았을 때의 그림은 아트 설정(FurnitureVisualData)의 '상태별 방향 그림'에서 고른다.
public interface IFurnitureStateSprite
{
    // 지금 보여 줄 상태 그림. null이면 아트 설정(FurnitureVisualData) 그림을 그대로 쓴다.
    Sprite CurrentSprite { get; }
}
