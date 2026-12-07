using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerResultSlot : MonoBehaviour
{
    [SerializeField] private Image _jobIcon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _jobText;
    [SerializeField] private TextMeshProUGUI _killText;
    [SerializeField] private TextMeshProUGUI _damageText;
    [SerializeField] private TextMeshProUGUI _expText;

    public void SetSlot(PlayerResultData data)
    {
        var jobData = GameDataManager.Instance.GetData<JobData>(data.JobId.ToString());
        _jobIcon.sprite = jobData.JobIcon;
        _nameText.text = data.PlayerName.ToString();
        _jobText.text = jobData.JobName;
        _killText.text = data.KillCount.ToString();
        _damageText.text = Mathf.RoundToInt(data.DamageDealt).ToString();
        _expText.text = Mathf.RoundToInt(data.ExpGained).ToString();
    }
}
