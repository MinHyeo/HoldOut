using TMPro;
using Unity.Netcode;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    [SerializeField] private TMP_Text _timeText;

    private void Update()
    {
        double elapsed = NetworkManager.Singleton.ServerTime.Time
                        - GameManager.Instance.MatchState.MatchStartTime.Value;

        int minutes = (int)(elapsed / 60);
        int seconds = (int)(elapsed % 60);
        _timeText.text = $"{minutes:00}:{seconds:00}";
    }
}
