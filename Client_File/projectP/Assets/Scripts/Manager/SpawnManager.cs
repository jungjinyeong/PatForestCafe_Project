using System.Collections.Generic;
using UniRx;
using UnityEngine;

// 손님을 내보내고 거두는 곳. 언제 들어올지는 BusinessModel이 정하고(GuestArrived), 여기서는 1층 출입구에 세운다.
public class SpawnManager : MonoBehaviour
{
    [Header("NPC Prefabs")]
    [SerializeField] private GameObject[] mNpcPrefabs;

    [Header("UI")]
    [SerializeField] private GameObject mLobbyCharUIPrefab;

    private readonly List<CharNpc> mSpawnedNPCs = new();
    private readonly CompositeDisposable mDisposables = new CompositeDisposable();

    // 지금 카페에 있는 손님 수(마감 때 모두 나갔는지 확인).
    public IReadOnlyReactiveProperty<int> ActiveCount => mActiveCount;
    private readonly ReactiveProperty<int> mActiveCount = new ReactiveProperty<int>(0);

    private void OnDestroy() => mDisposables.Dispose();

    // 로비 씬이 준비된 뒤 한 번 부른다(손님 프리팹은 씬의 GameModeLobby가 들고 있다).
    public void SetInfo(GameObject lobbyCharUIPrefab, GameObject[] npcPrefabs)
    {
        mLobbyCharUIPrefab = lobbyCharUIPrefab;
        mNpcPrefabs = npcPrefabs;
        RegisterNPCPools();

        mDisposables.Clear();
        GameInstance.Model.Business.GuestArrived.Subscribe(_ => SpawnGuest()).AddTo(mDisposables);
        GameInstance.Model.Business.State.Where(s => s == eBusinessState.Closing).Subscribe(_ => NotifyClosing()).AddTo(mDisposables);
    }

    // 진열대에서 골랐지만 아직 결제하지 않은 빵. 저장할 때 창고로 돌려놓는다(손님은 저장하지 않는다).
    public List<int> GetUnpaidBreads()
    {
        var breads = new List<int>();
        foreach (var npc in mSpawnedNPCs)
        {
            if (npc != null && npc.UnpaidBreadTid != 0)
                breads.Add(npc.UnpaidBreadTid);
        }
        return breads;
    }

    public void ReturnToPool(CharNpc npc)
    {
        if (npc == null) return;
        mSpawnedNPCs.Remove(npc);
        mActiveCount.Value = mSpawnedNPCs.Count;

        if (GameInstance.Pool != null)
            GameInstance.Pool.Despawn(npc.gameObject.name, npc.gameObject);
        else
            Destroy(npc.gameObject);
    }

    // 남은 손님을 모두 바로 내보낸다(치트·재시작용).
    public void DespawnAll()
    {
        foreach (var npc in new List<CharNpc>(mSpawnedNPCs))
        {
            if (npc != null)
                npc.ForceLeave();
        }
        mSpawnedNPCs.Clear();
        mActiveCount.Value = 0;
    }

    private void NotifyClosing()
    {
        foreach (var npc in new List<CharNpc>(mSpawnedNPCs))
        {
            if (npc != null)
                npc.OnClosing();
        }
    }

    private void RegisterNPCPools()
    {
        if (mNpcPrefabs == null || GameInstance.Pool == null) return;
        foreach (var prefab in mNpcPrefabs)
        {
            if (prefab != null)
                GameInstance.Pool.RegisterPool(prefab.name, prefab);
        }
    }

    private void SpawnGuest()
    {
        var entrance = GameInstance.WayPoint != null ? GameInstance.WayPoint.GetLobbyEntranceGroup() : null;
        var spawnPoints = entrance != null ? entrance.GetSpawnPoints() : null;
        if (mNpcPrefabs == null || mNpcPrefabs.Length == 0 || spawnPoints == null || spawnPoints.Length == 0)
        {
            Logger.Warning("[SpawnManager] 손님 프리팹이나 1층 출입구가 없어 손님이 들어오지 못했습니다.");
            return;
        }

        var spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        var prefab = mNpcPrefabs[Random.Range(0, mNpcPrefabs.Length)];
        var npcObj = GameInstance.Pool != null
            ? GameInstance.Pool.Spawn(prefab.name, spawnPoint.transform.position, Quaternion.identity)
            : Instantiate(prefab, spawnPoint.transform.position, Quaternion.identity);
        var npc = npcObj != null ? npcObj.GetComponent<CharNpc>() : null;
        if (npc == null)
        {
            Logger.Error($"[SpawnManager] '{prefab.name}' 프리팹에 CharNpc가 없습니다.");
            if (npcObj != null)
                Destroy(npcObj);
            return;
        }

        AttachLobbyCharUI(npcObj);
        if (!mSpawnedNPCs.Contains(npc))
            mSpawnedNPCs.Add(npc);
        mActiveCount.Value = mSpawnedNPCs.Count;
        GameInstance.Model.Business.RecordVisitor();

        npc.Init(entrance, spawnPoint);
    }

    private void AttachLobbyCharUI(GameObject npcObj)
    {
        if (mLobbyCharUIPrefab == null || npcObj.GetComponentInChildren<LobbyCharUI>(true) != null)
            return;

        Instantiate(mLobbyCharUIPrefab, npcObj.transform).transform.localPosition = Vector3.zero;
    }
}
