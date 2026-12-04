using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class OffScreenIndicatorManager : MonoBehaviour
{
    [SerializeField] private GameObject _indicatorPrefab;
    [SerializeField] private RectTransform _canvasRect;
    //[SerializeField] private Camera _camera = Camera.main;

    private readonly List<OffScreenIndicator> _spawned = new();

    private void OnEnable()
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.ClientId == NetworkManager.Singleton.LocalClientId)
                continue;   // 내 캐릭터는 표시 안 함
            if (client.PlayerObject == null)
                continue;

            GameObject obj = Instantiate(_indicatorPrefab, _canvasRect);
            var indicator = obj.GetComponent<OffScreenIndicator>();
            indicator.Setup(client.PlayerObject.transform, _canvasRect, Camera.main);
            _spawned.Add(indicator);
        }
    }

    private void OnDisable()
    {
        foreach (var indicator in _spawned)
            Destroy(indicator.gameObject);
        _spawned.Clear();
    }
}