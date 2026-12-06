using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Reviver : MonoBehaviour
{
    [SerializeField] private Character _character;
    [SerializeField] private float _reviveRange = 1.1f;

    private bool _isRevivePressed;
    private NetworkObject _sentTarget;   // 마지막으로 서버에 알린 부활 대상

    public float ReviveRange => _reviveRange;

    private void Update()
    {
        if (_character.IsOwner == false || _character.IsSpawned == false)
            return;

        // 내가 쓰러져 있으면 대상 없음으로 처리 (서버도 거부하지만, 다시 일어났을 때 재전송되도록)
        bool canRevive = _isRevivePressed
            && (_character.TryGetComponent(out CharacterHealth myHealth) == false || myHealth.IsDowned == false);
        CharacterHealth target = canRevive ? FindNearestDownedAlly() : null;
        NetworkObject targetObject = target != null ? target.NetworkObject : null;

        // 매 프레임 RPC를 보내지 않고, 대상이 바뀔 때만 시작/중단을 알린다
        if (targetObject == _sentTarget)
            return;

        _sentTarget = targetObject;
        if (targetObject != null)
        {
            _character.StartReviveRpc(targetObject);
        }
        else
        {
            _character.StopReviveRpc();
        }
    }

    private CharacterHealth FindNearestDownedAlly()
    {
        CharacterHealth nearest = null;
        float nearestSqr = _reviveRange * _reviveRange;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject player = client.PlayerObject;
            if (player == null || player == _character.NetworkObject)
                continue;

            if (!player.TryGetComponent(out CharacterHealth health) || health.IsDowned == false)
                continue;

            float sqr = (player.transform.position - transform.position).sqrMagnitude;
            if (sqr <= nearestSqr)
            {
                nearestSqr = sqr;
                nearest = health;
            }
        }
        return nearest;
    }

    private void OnRevive(InputValue value)
    {
        _isRevivePressed = value.isPressed;
        Debug.Log(_isRevivePressed);
    }
}
