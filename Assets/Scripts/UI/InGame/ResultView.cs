using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResultView : UIBase
{
    [SerializeField] private TextMeshProUGUI _elapsedTimeText;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _totalKillText;
    [SerializeField] private TextMeshProUGUI _totalExpText;
    [SerializeField] private List<PlayerResultSlot> _resultSlotList;

    [SerializeField] private UIButton _backToLobbyButton;

    private void OnEnable()
    {
        var result = GameManager.Instance.MatchResult;
        Debug.Log($"{result.ElapsedTime / 60f}");

        int minutes = Mathf.FloorToInt(result.ElapsedTime / 60f);
        int seconds = Mathf.FloorToInt(result.ElapsedTime % 60f);
        _elapsedTimeText.text = $"{minutes:00}:{seconds:00}";
        _levelText.text = result.ReachedLevel.ToString();
        _totalKillText.text = result.TotalKillCount.ToString();
        _totalExpText.text = Mathf.RoundToInt(result.TotalExpGained).ToString();

        var players = result.PlayerResults;
        for (int i = 0; i < _resultSlotList.Count; i++)
        {
            if (i < players.Count)
            {
                _resultSlotList[i].gameObject.SetActive(true);
                _resultSlotList[i].SetSlot(players[i]);
            }
            else
            {
                _resultSlotList[i].gameObject.SetActive(false);
            }
        }

        _backToLobbyButton.BindOnClickButtonEvent(OnClickBackToLobbyButton);
    }

    private void OnDisable()
    {
        _backToLobbyButton.UnBindOnClickButtonEvent(OnClickBackToLobbyButton);
    }

    private void OnClickBackToLobbyButton()
    {
        // 서버가 Phase를 Room으로 바꾸면 GameManager가 모든 클라이언트의 화면을 방으로 전환한다
        GameManager.Instance.MatchState.RequestReturnToRoom();
    }
}