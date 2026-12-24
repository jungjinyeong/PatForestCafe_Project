using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 로비 층 모양 데이터(웹시안 "클로버 나무 카페" game.js의 maps 배열에서 옮김). 에디터 메뉴 Tools/Lobby/로비 맵 생성(LobbyMapBuilder)이
// 이 데이터로 World_* 프리팹의 타일맵(바닥·벽 3줄·47칸 외곽선·배치 칸)을 다시 칠한다. 런타임에서는 쓰지 않는다.
// 좌표는 웹시안 그대로(칸 단위, x 오른쪽 · y 아래로 증가). 생성기가 위아래를 뒤집고 층 가운데가 원점이 되게 옮긴다.
[CreateAssetMenu(fileName = "LobbyMapLayout", menuName = "Lobby/Map Layout Data")]
public class LobbyMapLayoutData : ScriptableObject
{
    [Serializable]
    public class Room
    {
        public int X;
        public int Y;
        public int W;
        public int H;
        [Tooltip("바닥 재질 키(Materials의 Key) — oak, cream, deck, garden, stone, wood, brick")]
        public string Material;
    }

    // 칸막이: 웹시안의 세로 칸막이 선(x칸 왼쪽 경계, y칸부터 h칸). 그 오른쪽 1칸 열을 외곽선 칸으로 바꾼다(배치 불가).
    // 생성기가 같은 열의 맨 위 토막은 위로, 맨 아래 토막은 아래로 바깥 외곽선까지 늘린다(토막 사이만 문으로 남는다).
    // 토막이 하나뿐인 열은 바깥까지 더 가까운 쪽으로만 늘린다.
    [Serializable]
    public class Partition
    {
        public int X;
        public int Y;
        public int H;
    }

    [Serializable]
    public class MaterialTile
    {
        public string Key;
        public TileBase Tile;
        [Tooltip("있으면 (x+y)가 홀수인 칸에 쓴다(체크무늬)")]
        public TileBase AltTile;
    }

    // 뒤쪽 벽 3줄(위 → 아래). 벽 가구·벽지는 이 줄들에 붙는다.
    [Serializable]
    public class WallSet
    {
        public TileBase Top;
        public TileBase Middle;
        public TileBase Bottom;
    }

    [Serializable]
    public class FloorLayout
    {
        [Tooltip("메모용 — 웹시안 층 이름")]
        public string Source;
        public GameObject WorldPrefab;
        public List<Room> Rooms = new List<Room>();
        public List<Partition> Partitions = new List<Partition>();
        public WallSet Wall = new WallSet();
        [Tooltip("47칸 외곽선 RuleTile(wall_band_47). 외곽 고리 칸과 칸막이 칸에 칠한다.")]
        public TileBase Outline;
    }

    [Tooltip("웹시안 1칸 = 게임 몇 칸인지(소수 가능). 방·칸막이 경계 좌표에 곱하고 내림한다 — 붙은 방은 같은 경계를 써서 틈이 생기지 않는다. " +
             "뒤쪽 벽 3줄·칸막이·외곽선 두께는 그대로. 2026-12-24 = 1.5배.")]
    [Min(1f)] public float CellScale = 1.5f;

    public List<MaterialTile> Materials = new List<MaterialTile>();
    public List<FloorLayout> Floors = new List<FloorLayout>();

    public MaterialTile FindMaterial(string key)
    {
        return Materials.Find(m => m != null && m.Key == key);
    }
}
