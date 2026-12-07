using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

// 레벨업 카드 선택 화면.
// - 서로 다른 스탯 카드 3장을 보여주고, 내 현재 강화 단계(Lv, %)를 카드에 표시한다.
// - 카드를 고르면 창을 닫지 않고, 고른 카드를 강조한 채 동료들의 선택을 기다린다.
// - 모두 고르면 서버가 일시정지를 풀고, MatchState가 이 창을 닫는다.
public class LevelUpContent : UIBase
{
    [SerializeField] private List<UpgradeCardButton> buttonList;

    [Header("제목")]
    [SerializeField] private RectTransform _titleRoot;
    [SerializeField] private TextMeshProUGUI _subtitleText;

    [Header("동료 선택 현황")]
    [SerializeField] private TextMeshProUGUI _waitLabelText;
    [SerializeField] private TextMeshProUGUI _waitCountText;
    [SerializeField] private List<PartyFaceSlot> _faceSlots;

    [Header("사운드 (선택)")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _openSound;
    [SerializeField] private AudioClip _selectSound;

    [Header("연출")]
    [SerializeField] private float _cardAppearInterval = 0.07f;
    [SerializeField] private float _titlePopScale = 1.3f;

    private const string UpgradePathFormat = "Data/Job/UpgradeStat/{0}";
    // 글꼴에 '·'(U+00B7)가 없어서 '|'로 구분한다
    private const string SubtitleFormat = "팀 레벨 <color=#7FD4FF>Lv {0}</color>  |  강화 하나를 고르세요";
    private const string WaitingOthersLabel = "동료 선택 대기 중";
    private const string ChooseLabel = "선택 현황";

    private readonly List<StatType> _statPool = new();
    private readonly List<Character> _sortedCharacters = new();
    private bool _hasSelected;

    private void OnEnable()
    {
        _hasSelected = false;

        var partyProgress = GameManager.Instance.PartyProgress;
        _subtitleText.text = string.Format(SubtitleFormat, partyProgress.Level.Value);

        RollCards();

        partyProgress.ChosenClients.OnListChanged += HandleChosenChanged;
        Character.OnCharacterSpawned += HandleCharacterChanged;
        Character.OnCharacterDespawned += HandleCharacterChanged;

        // 이미 골랐는데 창이 다시 열린 경우 (예: UI 재생성) 선택 불가 상태로 시작
        if (partyProgress.ChosenClients.Contains(NetworkManager.Singleton.LocalClientId))
        {
            _hasSelected = true;
            foreach (var button in buttonList)
                button.SetState(UpgradeCardButton.CardState.Dimmed);
        }

        RefreshWaitPanel();

        if (_titleRoot != null)
            _titleRoot.localScale = Vector3.one * _titlePopScale;

        PlaySound(_openSound);
    }

    private void OnDisable()
    {
        foreach (var button in buttonList)
        {
            button.OnClickUpgradeCard -= OnClickButton;
        }

        if (GameManager.Instance != null && GameManager.Instance.PartyProgress != null)
        {
            GameManager.Instance.PartyProgress.ChosenClients.OnListChanged -= HandleChosenChanged;
        }
        Character.OnCharacterSpawned -= HandleCharacterChanged;
        Character.OnCharacterDespawned -= HandleCharacterChanged;
    }

    private void Update()
    {
        if (_titleRoot != null)
        {
            float t = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            _titleRoot.localScale = Vector3.Lerp(_titleRoot.localScale, Vector3.one, t);
        }
    }

    // 서로 다른 스탯 카드를 카드 수만큼 고른다
    private void RollCards()
    {
        _statPool.Clear();
        foreach (StatType type in System.Enum.GetValues(typeof(StatType)))
            _statPool.Add(type);

        for (int i = _statPool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (_statPool[i], _statPool[j]) = (_statPool[j], _statPool[i]);
        }

        Character localCharacter = GetLocalCharacter();
        for (int i = 0; i < buttonList.Count; i++)
        {
            var button = buttonList[i];
            button.OnClickUpgradeCard -= OnClickButton;

            var type = _statPool[i % _statPool.Count];
            var data = GameDataManager.Instance.GetData<UpgradeData>(string.Format(UpgradePathFormat, type)) as StatUpdateData;
            if (data == null)
            {
                button.gameObject.SetActive(false);
                continue;
            }

            button.gameObject.SetActive(true);
            var state = localCharacter != null ? localCharacter.GetUpgradeState(type) : default;
            button.SetUpgradeCard(data, state);
            button.SetState(UpgradeCardButton.CardState.Normal);
            button.PlayAppear(i * _cardAppearInterval);
            button.OnClickUpgradeCard += OnClickButton;
        }
    }

    private void OnClickButton(StatType type)
    {
        if (_hasSelected)
            return;

        var character = GetLocalCharacter();
        if (character == null)
            return;

        _hasSelected = true;
        character.RequestUpgradeRpc(string.Format(UpgradePathFormat, type));

        foreach (var button in buttonList)
        {
            button.SetState(button.StatType == type
                ? UpgradeCardButton.CardState.Selected
                : UpgradeCardButton.CardState.Dimmed);
        }

        RefreshWaitPanel();
        PlaySound(_selectSound);
    }

    private void HandleChosenChanged(NetworkListEvent<ulong> changeEvent) => RefreshWaitPanel();
    private void HandleCharacterChanged(Character character) => RefreshWaitPanel();

    private void RefreshWaitPanel()
    {
        var chosen = GameManager.Instance.PartyProgress.ChosenClients;

        _sortedCharacters.Clear();
        _sortedCharacters.AddRange(Character.SpawnedCharacters);
        _sortedCharacters.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

        int chosenCount = 0;
        for (int i = 0; i < _faceSlots.Count; i++)
        {
            if (i >= _sortedCharacters.Count)
            {
                _faceSlots[i].Hide();
                continue;
            }

            var character = _sortedCharacters[i];
            bool hasChosen = chosen.Contains(character.OwnerClientId);
            if (hasChosen)
                chosenCount++;

            var jobData = GameDataManager.Instance.GetData<JobData>(character.JobId.Value.ToString());
            _faceSlots[i].SetSlot(jobData != null ? jobData.JobFaceIcon : null, hasChosen);
        }

        _waitCountText.text = $"{chosenCount} / {_sortedCharacters.Count}";
        _waitLabelText.text = _hasSelected ? WaitingOthersLabel : ChooseLabel;
    }

    private static Character GetLocalCharacter()
    {
        var playerObject = NetworkManager.Singleton.LocalClient?.PlayerObject;
        return playerObject != null ? playerObject.GetComponent<Character>() : null;
    }

    private void PlaySound(AudioClip clip)
    {
        if (_audioSource != null && clip != null)
            _audioSource.PlayOneShot(clip);
    }
}
