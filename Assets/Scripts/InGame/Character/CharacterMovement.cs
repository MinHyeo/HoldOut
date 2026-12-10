using System;
using Unity.Netcode;
using Unity.Services.Matchmaker.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Rendering.DebugUI;

[RequireComponent(typeof(Rigidbody2D))]
public class CharacterMovement : NetworkBehaviour
{
    private NetworkVariable<float> _moveSpeed = new(4f);

    private Rigidbody2D _rigid;
    private PlayerInput _moveAction;
    private Vector2 _input;
    private readonly NetworkVariable<Vector2> _moveInput = new(
        Vector2.zero,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);

    public event Action<Vector2> OnMoveInputChanged;

    private void Awake()
    {
        _moveAction = GetComponent<PlayerInput>();
        _rigid = GetComponent<Rigidbody2D>();
        _rigid.gravityScale = 0;
        _rigid.freezeRotation = true;
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            _rigid.bodyType = RigidbodyType2D.Dynamic;
        }
        else
        {
            _rigid.bodyType = RigidbodyType2D.Kinematic;
        }

        _moveAction.enabled = IsOwner;
        _moveInput.OnValueChanged += HandleMoveInputChanged;
    }

    public override void OnNetworkDespawn()
    {
        _moveInput.OnValueChanged -= HandleMoveInputChanged;
    }

    // 쓰러지면 이 컴포넌트가 꺼지는데, 마지막 속도가 남아 있으면 쓰러진 채로 계속 미끄러져 간다
    private void OnDisable()
    {
        if (_rigid != null)
            _rigid.linearVelocity = Vector2.zero;

        if (IsSpawned && IsOwner && _moveInput.Value != Vector2.zero)
            _moveInput.Value = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (IsOwner == false)
            return;

        // 일시정지 중엔 남은 속도로 미끄러지지 않도록 정지시킨다
        if (GameManager.Instance.MatchState.IsRoundPaused.Value)
        {
            _rigid.linearVelocity = Vector2.zero;
            return;
        }

        _rigid.linearVelocity = _input.normalized * _moveSpeed.Value;

        Vector2 rounded = new(Mathf.Round(_input.x), Mathf.Round(_input.y));
        if (_moveInput.Value != rounded)
            _moveInput.Value = rounded;
    }

    public void SetMoveSpeed(float speed)
    {
        if (IsServer == false)
            return;

        _moveSpeed.Value = speed;
    }

    private void OnMove(InputValue value)
    {
        if (IsOwner == false)
            return;   // 남의 캐릭터면 무시

        _input = value.Get<Vector2>();
    }

    private void HandleMoveInputChanged(Vector2 previous, Vector2 current)
    {
        OnMoveInputChanged?.Invoke(current);
    }
}