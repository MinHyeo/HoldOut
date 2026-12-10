using System;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Monster : NetworkBehaviour
{
    [Header("기초 능력치")]
    [SerializeField] private float _maxHp = 30f;
    [SerializeField] private float _moveSpeed = 2f;
    [SerializeField] private float _retargetInterval = 0.5f;
    [SerializeField] private float _exp = 10f;
    [SerializeField] private SpriteRenderer _sprite;

    [Header("공격 능력치")]
    [SerializeField] private float _attackRange = 1f;
    [SerializeField] private float _damage = 2f;
    [SerializeField] private float _attackCooldown = 1f;
    private float _attackTimer;

    private readonly NetworkVariable<float> _hp = new(30f);

    private Transform _target;
    private float _retargetTimer;

    public bool IsAlive => _hp.Value > 0f;

    private Animator _anim;

    public event Action<Monster> OnDespawned;

    private void Awake()
    {
        _anim = GetComponentInChildren<Animator>();
        var rigid = GetComponent<Rigidbody2D>();
        rigid.bodyType = RigidbodyType2D.Kinematic;
        rigid.gravityScale = 0f;
    }

    /// <summary>
    /// 서버 전용. Spawn() 전에 호출해야 OnNetworkSpawn에서 강화된 체력으로 시작한다.
    /// </summary>
    public void ApplyScaling(float hpMultiplier, float damageMultiplier, float speedMultiplier)
    {
        _maxHp *= hpMultiplier;
        _damage *= damageMultiplier;
        _moveSpeed *= speedMultiplier;
        _exp *= hpMultiplier;   // 체력이 늘어난 만큼 처치 보상도 같은 배율로
    }

    public override void OnNetworkSpawn()
    {
        _hp.OnValueChanged += HandleHpChanged;

        if (IsServer)
        {
            _hp.Value = _maxHp;
            _retargetTimer = 0f;
        }
    }

    public override void OnNetworkDespawn()
    {
        _hp.OnValueChanged -= HandleHpChanged;
        OnDespawned?.Invoke(this);
        OnDespawned = null;
    }

    // 피격음. 처치음은 처치한 플레이어의 CharacterCombat이 RPC로 보낸다 (디스폰과 순서가 꼬이지 않도록)
    private void HandleHpChanged(float previous, float current)
    {
        if (current < previous && current > 0f)
            SoundManager.Play(SfxType.MonsterHit);
    }

    private void Update()
    {
        if (IsServer == false || IsAlive == false || GameManager.Instance.MatchState.IsRoundPaused.Value)
            return;

        _retargetTimer -= Time.deltaTime;
        if (_retargetTimer <= 0f)
        {
            _target = FindNearestAlivePlayer();
            _retargetTimer = _retargetInterval;
        }

        if (_target == null)
            return;

        _attackTimer -= Time.deltaTime;

        float distance = Vector2.Distance(transform.position, _target.position);
        if (distance <= _attackRange)
        {
            _anim.SetFloat("Speed", 0f);
            if (_attackTimer <= 0)
            {
                Attack();
            }
        }
        else
        {
            _anim.SetFloat("Speed", 1f);
            Vector2 dir = ((Vector2)_target.position - (Vector2)transform.position).normalized;
            transform.position += (Vector3)(dir * (_moveSpeed * Time.deltaTime));
        }
           
    }

    private void Attack()
    {
        _attackTimer = _attackCooldown;

        if (_target.TryGetComponent<CharacterHealth>(out CharacterHealth health) == false || health.IsDowned)
            return;

        health.TakeDamage(_damage);
    }

    private Transform FindNearestAlivePlayer()
    {
        Transform nearest = null;
        float nearestSqr = float.MaxValue;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            NetworkObject player = client.PlayerObject;
            if (player == null)
                continue;
            if (player.TryGetComponent(out CharacterHealth health) && health.IsDowned)
                continue;

            float sqr = (player.transform.position - transform.position).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = player.transform;
            }
        }
        return nearest;
    }

    public void TakeDamage(float damage, CharacterCombat attacker)
    {
        if (IsServer == false || IsAlive == false)
            return;

        _hp.Value -= damage;
        bool isKill = _hp.Value <= 0f;
        attacker?.ReportDamage(damage, isKill, _exp);
        if (isKill)
        {
            Die();
        }
    }

    private void Die()
    {
        NetworkObject.Despawn(destroy: true);   // 모든 화면에서 사라짐
        GameManager.Instance.PartyProgress.AddProgressExp(_exp);
    }
}