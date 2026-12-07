using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    [SerializeField] private MatchState _matchState;


    private readonly List<NetworkObject> _spawned = new List<NetworkObject>();

    private void OnEnable()
    {
        _matchState.Phase.OnValueChanged += HandlePhaseChaged;
    }

    private void OnDisable()
    {
        _matchState.Phase.OnValueChanged -= HandlePhaseChaged;
    }

    private void HandlePhaseChaged(GamePhase previous, GamePhase current)
    {
        if (NetworkManager.Singleton.IsServer == false)
            return;

        if(current == GamePhase.InGame)
        {
            SpawnAllCharacter();
            return;
        }

        if(previous == GamePhase.InGame)
        {
            DespawnAllCharacter();
            return;
        }
    }

    private void SpawnAllCharacter()
    {
        DespawnAllCharacter();

        List<RoomPlayerState> players = _matchState.GetPlayers();
        var usedJobs = new HashSet<string>();
        foreach (var player in players)
        {
            usedJobs.Add(player.JobId.ToString());
        }

        for(int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var instance = GameObjectManager.Instance.CreateObject("Character", Vector3.zero).GetComponent<NetworkObject>();

            var character = instance.GetComponent<Character>();
            if (character == null)
                return;

            // 랜덤 직업은 스폰 전에 서버가 실제 직업으로 확정 (Random 데이터는 능력치가 없음)
            string jobId = player.JobId.ToString();
            if (jobId == MatchState.RandomJobId)
            {
                jobId = PickRandomJob(usedJobs);
                usedJobs.Add(jobId);
            }

            character.SetInitialJob(jobId);

            instance.SpawnAsPlayerObject(player.ClientId, destroyWithScene: true);
            _spawned.Add(instance);
        }
    }

    // 아직 아무도 고르지 않은 실제 직업 중 하나를 고른다. 다 찼으면 중복을 허용한다.
    private string PickRandomJob(HashSet<string> usedJobs)
    {
        var candidates = new List<string>();
        var allJobs = new List<string>();
        foreach (var job in GameDataManager.Instance.GetAllDataByType<JobData>())
        {
            if (job.Id == MatchState.RandomJobId || job.Hp <= 0f)
                continue;

            allJobs.Add(job.Id);
            if (usedJobs.Contains(job.Id) == false)
                candidates.Add(job.Id);
        }

        var pool = candidates.Count > 0 ? candidates : allJobs;
        return pool[Random.Range(0, pool.Count)];
    }

    private void DespawnAllCharacter()
    {
        foreach(var spawn in _spawned)
        {
            // 접속 종료로 이미 파괴된 플레이어 캐릭터는 건너뛴다
            if (spawn != null && spawn.IsSpawned)
            {
                spawn.Despawn();
            }
        }
        _spawned.Clear();
    }
}
