using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CharacterCombat : NetworkBehaviour 
{
    private readonly List<Ability> _abilities = new();
    private readonly Dictionary<int, ProjectileEffect> _projectileEffects = new();

    public readonly NetworkVariable<int> KillCount = new(0);
    public readonly NetworkVariable<float> DamageDealt = new(0);
    public readonly NetworkVariable<int> ReviveCount = new(0);   // 이 캐릭터가 부활을 완료시킨 횟수

    // 이 캐릭터가 처치해서 파티에 기여한 경험치 (서버 전용, 결과창 개인별 EXP)
    public float ExpGained { get; private set; }

    public Character Character { get; private set; }

    public void InitAbilities(JobData data, Character character)
    {
        if (IsServer == false)
            return;

        Character = character;

        _abilities.Clear();
        foreach(var abilityData in data.AbilityDatas)
        {
            AddAbility(abilityData);
        }
    }

    public void AddAbility(AbilityData data)
    {
        _abilities.Add(data.CreateAbility(this));
    }

    private void Update()
    {
        if (IsServer == false || GameManager.Instance.MatchState.IsRoundPaused.Value)
            return;

        foreach(var ability in _abilities)
        {
            ability.Tick(Time.deltaTime);
            ability.OnUpdate(Time.deltaTime);
        }
    }

    public void ReportDamage(float amount, bool isKill, float killExp = 0f)
    {
        if (IsServer == false)
            return;

        DamageDealt.Value += amount;
        if (isKill)
        {
            KillCount.Value++;
            ExpGained += killExp;
            PlaySfxRpc(SfxType.MonsterDie);
        }
    }

    // 서버에서 일어난 일을 모든 화면에서 소리로 들려준다 (연출 RPC가 따로 없는 경우에만 사용)
    [Rpc(SendTo.ClientsAndHost)]
    public void PlaySfxRpc(SfxType type)
    {
        SoundManager.Play(type);
    }

    [Rpc(SendTo.ClientsAndHost)]
    public void PlayWarriorClientRpc(Vector2 dir, string abilityId, float rangeScale)
    {
        var data = GameDataManager.Instance.GetData<AbilityData>(abilityId);
        var warriorData = (WarriorData)data;
        SoundManager.Play(SfxType.WarriorSlash);

        Vector3 spawnPosition = new Vector3(dir.x, dir.y, 0);
        GameObject effect = GameObjectManager.Instance.CreateObject(warriorData.effectPath, Vector3.zero);
        effect.transform.SetParent(transform);
        effect.transform.localPosition = spawnPosition * rangeScale;
        effect.transform.localScale = Vector3.one * rangeScale;   // 풀에서 재사용되므로 매번 절대값으로 설정

        if(effect.TryGetComponent(out WarriorEffect warrior))
        {
            warrior.Play(dir, warriorData.halfAngle, 0.5f);
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    public void PlayProjectileClientRpc(int projectileId, Vector2 origin, Vector2 direction, float speed, float lifeTime, string effectPath, SfxType shootSfx)
    {
        SoundManager.Play(shootSfx);

        GameObject obj = GameObjectManager.Instance.CreateObject(effectPath, origin);
        if (obj == null || obj.TryGetComponent(out ProjectileEffect projectile) == false)
            return;

        // 화살 회전
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // id로 기억해두기
        _projectileEffects[projectileId] = projectile;

        // 받은 방향·속도·수명으로 날리기. 끝나면 목록에서 제거
        projectile.Play(direction, speed, lifeTime, () => _projectileEffects.Remove(projectileId));
    }

    [Rpc(SendTo.ClientsAndHost)]
    public void ProjectileHitClientRpc(int arrowId)
    {
        // 서버에서 맞았다고 알려주면 그 화살 그림을 바로 사라지게
        if (_projectileEffects.TryGetValue(arrowId, out ProjectileEffect projectile))
        {
            projectile.Finish();
        }
        SoundManager.Play(SfxType.ArrowHit);
    }

    [Rpc(SendTo.ClientsAndHost)]
    public void ExplodeClientRpc(int id, Vector2 center, float radius, string explosionEffectPath)
    {
        if (_projectileEffects.TryGetValue(id, out ProjectileEffect projectile))
            projectile.Finish();

        SoundManager.Play(SfxType.Explosion);
        GameObject obj = GameObjectManager.Instance.CreateObject(explosionEffectPath, center);
        if (obj != null && obj.TryGetComponent(out ExplosionEffect explosion))
            explosion.Play(radius);
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 3f);   // 사거리
    }
}