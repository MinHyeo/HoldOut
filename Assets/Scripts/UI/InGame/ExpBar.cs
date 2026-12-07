using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpBar : MonoBehaviour
{
    [SerializeField] private Slider _slider;
    [SerializeField] private TextMeshProUGUI _levelNubmer;
    [SerializeField] private TextMeshProUGUI _expText;


    private void OnEnable()
    {
        PartyProgress progress = GameManager.Instance.PartyProgress;
        progress.PartyExp.OnValueChanged += HandleExpChanged;
        // 레벨이 오르면 필요 경험치가 바뀐다. 경험치와 레벨 중 어느 쪽 변경이 먼저 와도 맞도록 둘 다 갱신
        progress.Level.OnValueChanged += HandleLevelChanged;
        Refresh();
    }

    private void OnDisable()
    {
        PartyProgress progress = GameManager.Instance.PartyProgress;
        progress.PartyExp.OnValueChanged -= HandleExpChanged;
        progress.Level.OnValueChanged -= HandleLevelChanged;
    }

    private void HandleExpChanged(float previous, float current) => Refresh();
    private void HandleLevelChanged(int previous, int current) => Refresh();

    private void Refresh()
    {
        PartyProgress progress = GameManager.Instance.PartyProgress;
        float current = progress.PartyExp.Value;
        float maxExp = progress.MaxExp;
        _slider.value = current / maxExp;

        // 몬스터 경험치에 배율이 붙어 소수가 나오므로 정수로 표시
        _expText.text = $"EXP {Mathf.FloorToInt(current)} / {Mathf.RoundToInt(maxExp)}";
        _levelNubmer.text = progress.Level.Value.ToString();
    }
}
