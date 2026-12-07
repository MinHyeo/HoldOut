using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PlayerResultSlot : MonoBehaviour
{
    [SerializeField] private Image _jobIcon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _jobText;
    [SerializeField] private TextMeshProUGUI _killText;
    [SerializeField] private TextMeshProUGUI _damageText;
    [FormerlySerializedAs("_expText")]
    [SerializeField] private TextMeshProUGUI _reviveText;

    public void SetSlot(PlayerResultData data)
    {
        var jobData = GameDataManager.Instance.GetData<JobData>(data.JobId.ToString());
        _nameText.text = data.PlayerName.ToString();
        if (jobData != null)
        {
            _jobIcon.sprite = jobData.JobIcon;
            _jobText.text = jobData.name;
        }
        _jobText.text = jobData.JobName;
        _killText.text = data.KillCount.ToString();
        _damageText.text = Mathf.RoundToInt(data.DamageDealt).ToString();
        _reviveText.text = data.ReviveCount.ToString();
    }
}
