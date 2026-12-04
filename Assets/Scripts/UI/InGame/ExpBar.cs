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
        int level = GameManager.Instance.PartyProgress.Level.Value;
        float maxExp = GameManager.Instance.PartyProgress.MaxExp;
        _levelNubmer.text = level.ToString();
        _slider.value = 0;
        _expText.text = $"EXP {0} / {maxExp}";

        GameManager.Instance.PartyProgress.PartyExp.OnValueChanged += HandleExpChanged;
    }

    private void OnDisable()
    {
        GameManager.Instance.PartyProgress.PartyExp.OnValueChanged -= HandleExpChanged;
    }

    private void HandleExpChanged(float previous, float current)
    {
        int level = GameManager.Instance.PartyProgress.Level.Value;
        float maxExp = GameManager.Instance.PartyProgress.MaxExp;
        _slider.value = current / maxExp;

        _expText.text = $"EXP {current} / {maxExp}";
        _levelNubmer.text = level.ToString();
    }
}
