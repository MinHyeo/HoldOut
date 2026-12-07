using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class JobSelectPopup : UIBase
{
    private Dictionary<string, JobSlot> _jobSlotList = new();

    [SerializeField] private GameObject _jobSlotPerfab;
    [SerializeField] private Transform _content;

    // 슬롯 표시 순서. 목록에 없는 직업은 맨 뒤에 붙는다
    [SerializeField] private string[] _jobOrder = { "Job_Warrior", "Job_Archer", "Job_Medic", "Job_Random" };

    [SerializeField] private UIButton _selectButton;
    [SerializeField] private UIButton _cancelButton;

    private JobSlot _selectedSlot;
    private string _selectedJobId = string.Empty;

    public event Action OnJobSelected;


    private void OnEnable()
    {
        UpdateJobSlots();

        _selectButton.BindOnClickButtonEvent(OnClickSelectButton);
        _cancelButton.BindOnClickButtonEvent(OnClickCancelButton);
    }

    private void OnDisable()
    {
        OnJobSelected = null;

        _selectButton.UnBindOnClickButtonEvent(OnClickSelectButton);
        _cancelButton.UnBindOnClickButtonEvent(OnClickCancelButton);
    }

    private void UpdateJobSlots()
    {
        if (_jobSlotList.Count > 0)
            return;

        var datas = GameDataManager.Instance.GetAllDataByType<JobData>()
            .OrderBy(data => OrderOf(data.Id));

        foreach(var data in datas)
        {
            var slotObject = Instantiate(_jobSlotPerfab, _content);
            var slot = slotObject.GetComponent<JobSlot>();
            slot.UpdateSlot(data);

            _jobSlotList.Add(data.Id, slot);
            slot.OnClickJobButton += SelectJob;
        }
    }

    private int OrderOf(string jobId)
    {
        int index = Array.IndexOf(_jobOrder, jobId);
        return index >= 0 ? index : int.MaxValue;
    }

    private void SelectJob(JobSlot slot)
    {
        if (_selectedSlot != null)
        {
            _selectedSlot.SetSelected(false);
        }

        _selectedSlot = slot;
        _selectedSlot.SetSelected(true);
        _selectedJobId = slot.JobId;
    }

    private void OnClickSelectButton()
    {
        if (string.IsNullOrEmpty(_selectedJobId))
            return;

        var matchState = GameManager.Instance.MatchState;
        matchState.RequestSelectJob(_selectedJobId);

        OnJobSelected?.Invoke();
        UIManager.Instance.CloseUI(UIRootType.PopupUI, UIType.JobSelectPopup);
    }

    private void OnClickCancelButton()
    {
        UIManager.Instance.CloseUI(UIRootType.PopupUI, UIType.JobSelectPopup);
    }
}
