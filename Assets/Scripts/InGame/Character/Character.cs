using Unity.Collections;
using Unity.Netcode;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class Character : NetworkBehaviour
{
    public NetworkVariable<FixedString64Bytes> JobId;
    public CharacterStats Stats { get; private set; } = new();

    private JobData _jobData;
    private bool _wasDowned = false;
    private int _downTriggerHash = Animator.StringToHash("Down");
    private int _isDownedHash = Animator.StringToHash("IsDowned");

    // 부활 (서버 전용 상태)
    private const float DefaultReviveRange = 1.1f;
    private const float ReviveRangeTolerance = 0.5f;   // 클라이언트 위치 지연 허용치
    private CharacterHealth _reviveTarget;

    // Component
    private Animator _anim;
    private CharacterCombat _combat;
    private CharacterMovement _movement;
    private CharacterHealth _health;
    private Reviver _reviver;

    private void Awake()
    {
        _anim = GetComponentInChildren<Animator>();
        _combat = GetComponentInChildren<CharacterCombat>();
        _movement = GetComponentInChildren<CharacterMovement>();
        _health = GetComponentInChildren<CharacterHealth>();
        _reviver = GetComponentInChildren<Reviver>();
    }

    private void Update()
    {
        // 부활 진행은 서버가 자기 시간(deltaTime)으로만 누적한다 → 클라이언트 프레임레이트와 무관
        if (IsServer == false || _reviveTarget == null)
            return;

        if (CanRevive(_reviveTarget) == false)
        {
            _reviveTarget = null;
            return;
        }

        if (GameManager.Instance.MatchState.IsRoundPaused.Value)
            return;

        _reviveTarget.TickRevive(Time.deltaTime);
        if (_reviveTarget.IsDowned == false)
        {
            _reviveTarget = null;
        }
    }

    private bool CanRevive(CharacterHealth target)
    {
        if (target == null || target.IsSpawned == false || target.IsDowned == false)
            return false;

        if (target == _health || _health.IsDowned)   // 자기 자신, 또는 쓰러진 상태로는 살릴 수 없음
            return false;

        float range = (_reviver != null ? _reviver.ReviveRange : DefaultReviveRange) + ReviveRangeTolerance;
        return (target.transform.position - transform.position).sqrMagnitude <= range * range;
    }

    public override void OnNetworkSpawn()
    {
        ApplyJob(JobId.Value.ToString());
        JobId.OnValueChanged += HandleJobChanged;
        Stats.OnValueChanged += ApplyStats;
        _health.OnHpChanged += HandleHpChanged;
    }

    public override void OnNetworkDespawn()
    {
        JobId.OnValueChanged -= HandleJobChanged;
        Stats.OnValueChanged -= ApplyStats;
        _health.OnHpChanged -= HandleHpChanged;
        _reviveTarget = null;
    }

    private void HandleJobChanged(FixedString64Bytes previous, FixedString64Bytes current)
    {
        ApplyJob(current.ToString());
    }

    private void ApplyJob(string jobId)
    {
        _jobData = GameDataManager.Instance.GetData<JobData>(jobId);
        if (_jobData == null)
            return;

        Stats.InitStat(_jobData);
        _anim.runtimeAnimatorController = _jobData.AnimatorController;
        _combat.InitAbilities(_jobData, this);
        _health.InitializeHp(Stats.MaxHp);
        _movement.SetMoveSpeed(Stats.MoveSpeed);
    }

    private void ApplyStats()
    {
        _health.IncreaseMaxHp(Stats.MaxHp);
        _movement.SetMoveSpeed(Stats.MoveSpeed);
    }

    private void HandleHpChanged(float hp, float maxHp)
    {
        // 직업 능력치가 적용되기 전(maxHp 0)의 값으로 다운 판정하지 않는다
        if (maxHp <= 0f)
            return;

        bool isDowned = hp <= 0f;
        if (isDowned == _wasDowned)
            return;

        _wasDowned = isDowned;
        if (isDowned)
        {
            Die();
        }
        else
        {
            Revive();
        }
    }

    private void Die()
    {
        _movement.enabled = false;
        _combat.enabled = false;
        _anim.SetTrigger(_downTriggerHash);
        _anim.SetBool(_isDownedHash, true);

        if (IsServer)
        {
            GameManager.Instance.MatchState.CheckAllDowned();
        }
    }

    private void Revive()
    {
        _movement.enabled = true;
        _combat.enabled = true;
        _anim.SetBool(_isDownedHash, false);
    }

    // Rpc
    [Rpc(SendTo.Server)]
    public void RequestUpgradeRpc(string path, RpcParams rpcParams = default)
    {
        // 자기 캐릭터에 대해서만, 레벨업 선택 중일 때만, 레벨업당 한 번만 적용
        ulong sender = rpcParams.Receive.SenderClientId;
        if (sender != OwnerClientId)
            return;

        var matchState = GameManager.Instance.MatchState;
        var partyProgress = GameManager.Instance.PartyProgress;
        if (matchState.Phase.Value != GamePhase.InGame || matchState.IsRoundPaused.Value == false)
            return;

        if (partyProgress.HasChosen(sender))
            return;

        var data = GameDataManager.Instance.GetData<UpgradeData>(path);
        if (data == null)
            return;

        data.Apply(this);
        partyProgress.NotifyUpgradeChosen(sender);
    }

    // 부활 시작: 대상이 바뀔 때만 한 번 보낸다. 실제 진행은 서버 Update에서.
    [Rpc(SendTo.Server)]
    public void StartReviveRpc(NetworkObjectReference targetRef, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        _reviveTarget = null;
        if (targetRef.TryGet(out NetworkObject targetObject)
            && targetObject.TryGetComponent(out CharacterHealth targetHealth)
            && CanRevive(targetHealth))
        {
            _reviveTarget = targetHealth;
        }
    }

    // 부활 중단: 키를 떼거나 대상이 범위를 벗어났을 때
    [Rpc(SendTo.Server)]
    public void StopReviveRpc(RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        _reviveTarget = null;
    }
}