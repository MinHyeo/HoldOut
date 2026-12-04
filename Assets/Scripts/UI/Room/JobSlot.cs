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
    [SerializeField] private StatGaugeUI _hpGauges;
    [SerializeField] private StatGaugeUI _atkGauges;
    [SerializeField] private StatGaugeUI _speedGauges;
    [SerializeField] private UIButton _button;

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

        _hpGauges.SetValue(10f / jobData.Hp);
        _atkGauges.SetValue(10f / jobData.Power);
        _speedGauges.SetValue(10f / jobData.MoveSpeed);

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