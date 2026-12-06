using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CharacterInfoSlot : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private GameObject _reviveIcon;
    [SerializeField] private Slider _hpSlider;

    private Character _character;
    private CharacterHealth _health;

    private void OnDisable()
    {
        if (_health != null)
        {
            _health.OnHpChanged -= HandleHpChanged;
            _health = null;
        }

        if (_character != null)
        {
            _character.JobId.OnValueChanged -= HandleJobChanged;
            _character = null;
        }
    }

    public void SetSlot(Character character)
    {
        if (character == null)
            return;

        _character = character;
        _character.JobId.OnValueChanged += HandleJobChanged;
        ApplyJobIcon(character.JobId.Value.ToString());

        _nameText.text = GameManager.Instance.MatchState.GetPlayerName(character.OwnerClientId);

        _health = character.GetComponent<CharacterHealth>();
        if (_health != null)
        {
            _health.OnHpChanged += HandleHpChanged;
            HandleHpChanged(_health.Hp, _health.MaxHp);
        }
    }

    private void HandleJobChanged(FixedString64Bytes previous, FixedString64Bytes current)
    {
        ApplyJobIcon(current.ToString());
    }

    private void ApplyJobIcon(string jobId)
    {
        JobData jobData = GameDataManager.Instance.GetData<JobData>(jobId);
        if (jobData != null)
        {
            _icon.sprite = jobData.JobFaceIcon;
        }
    }

    private void HandleHpChanged(float hp, float maxHp)
    {
        _hpSlider.maxValue = maxHp;
        _hpSlider.value = hp;

        // 직업 능력치가 적용되기 전(maxHp 0)에는 쓰러짐 표시를 하지 않는다
        _reviveIcon.SetActive(maxHp > 0f && hp <= 0f);
    }
}
