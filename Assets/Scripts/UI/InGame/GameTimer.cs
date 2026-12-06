using TMPro;
using Unity.Netcode;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    [SerializeField] private TMP_Text _timeText;

    private void Update()
    {
        // Play Mode 종료 / 연결 종료 중에는 NetworkManager나 GameManager가 먼저 사라질 수 있다
        var networkManager = NetworkManager.Singleton;
        if (networkManager == null || networkManager.IsListening == false
            || GameManager.Instance == null || GameManager.Instance.MatchState == null)
            return;

        double elapsed = GameManager.Instance.MatchState.GetElapsedTime();

        int minutes = (int)(elapsed / 60);
        int seconds = (int)(elapsed % 60);
        _timeText.text = $"{minutes:00}:{seconds:00}";
    }
}
