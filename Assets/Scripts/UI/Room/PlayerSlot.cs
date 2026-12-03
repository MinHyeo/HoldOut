using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSlot : UIBase
{
    [SerializeField] private GameObject _filledPanel;
    [SerializeField] private GameObject _emptyPanel;

    [Header("유저 정보")]
    [SerializeField] private GameObject _hostIcon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private GameObject _meIcon;

    [Header("직업")]
    [SerializeField] private Image _jobIcon;
    [SerializeField] private TextMeshProUGUI _jobNameText;
    
    public void SetSlot(string name, string jobId, bool isHost, bool isMe)
    {
        _filledPanel.SetActive(true);
        _emptyPanel.SetActive(false);

        _hostIcon.SetActive(isHost);
        _nameText.text = name;
        _meIcon.SetActive(isMe);

        JobData data = GameDataManager.Instance.GetData<JobData>(LabelType.Job, jobId);
        if (data == null)
            return;
        _jobIcon.sprite = data.JobIcon;
        _jobNameText.text = data.JobName;
    }

    public void SetEmpty()
    {
        _filledPanel.SetActive(false);
        _emptyPanel.SetActive(true);
    }
}
