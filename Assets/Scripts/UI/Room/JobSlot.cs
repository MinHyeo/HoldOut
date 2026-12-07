using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public class JobSlot : MonoBehaviour 
{
    private string _jobId;
    public string JobId => _jobId;

    [SerializeField] private GameObject _selectJob;
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private StatGaugeUI _hpGauges;
    [SerializeField] private StatGaugeUI _atkGauges;
    [SerializeField] private StatGaugeUI _speedGauges;
    [SerializeField] private UIButton _button;

    [Header("게이지 최대치 (이 값이면 칸이 가득 참)")]
    [SerializeField] private float _maxHp = 10f;
    [SerializeField] private float _maxPower = 10f;
    [SerializeField] private float _maxMoveSpeed = 7f;

    public event Action<JobSlot> OnClickJobButton;

    private void OnEnable()
    {
        _button.BindOnClickButtonEvent(OnClickButton);
    }

    private void OnDisable()
    {
        _button.UnBindOnClickButtonEvent(OnClickButton);
    }

    public void UpdateSlot(JobData jobData)
    {
        _jobId = jobData.Id;
        _icon.sprite = jobData.JobIcon;
        _nameText.text = jobData.name;
        _descriptionText.text = jobData.JobDescription;

        // 능력치가 높을수록 칸이 많이 차도록 최대치 대비 비율로 표시 (랜덤 직업은 0이라 빈 칸)
        _hpGauges.SetRatio(jobData.Hp / _maxHp);
        _atkGauges.SetRatio(jobData.Power / _maxPower);
        _speedGauges.SetRatio(jobData.MoveSpeed / _maxMoveSpeed);

        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        _selectJob.SetActive(isSelected);
    }

    private void OnClickButton()
    {
        OnClickJobButton?.Invoke(this);
    }
}