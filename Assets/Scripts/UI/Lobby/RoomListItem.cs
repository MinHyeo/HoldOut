using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomListItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _hostNameText;
    [SerializeField] private TextMeshProUGUI _countText;
    [SerializeField] private Button _joinButton;

    [Header("Player Icon")]
    [SerializeField] private Image[] _playerIcons;
    [SerializeField] private Sprite _filledIcon;
    [SerializeField] private Sprite _emptyIcon;

    public void Set(string roomName, string hostName, int current, int max, Action onClick)
    {
        _nameText.text = roomName;
        _hostNameText.text = $"방장 {hostName}";
        _countText.text = $"{current}/{max}";
        _joinButton.onClick.RemoveAllListeners();
        _joinButton.onClick.AddListener(() => onClick());

        UpdatePlayerIcons(current, max);
    }

    private void UpdatePlayerIcons(int currentCount, int maxPlayers)
    {
        for (int i = 0; i < _playerIcons.Length; i++)
        {
            bool isSlotInRoom = i < maxPlayers;
            _playerIcons[i].gameObject.SetActive(isSlotInRoom);

            if (isSlotInRoom == false)
                continue;

            _playerIcons[i].sprite = i < currentCount ? _filledIcon : _emptyIcon;
        }
    }
}
