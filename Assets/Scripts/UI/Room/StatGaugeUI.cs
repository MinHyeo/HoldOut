using UnityEngine;
using UnityEngine.UI;

public class StatGaugeUI : MonoBehaviour
{
    [SerializeField] private Image[] _pips;
    [SerializeField] private Sprite _filledSprite;
    [SerializeField] private Sprite _emptySprite;

    public void SetValue(float value)
    {
        for (int i = 0; i < _pips.Length; i++)
        {
            _pips[i].sprite = i < value ? _filledSprite : _emptySprite;
        }
    }

    // ratio(0~1)만큼 칸을 채운다. 0보다 크면 최소 1칸
    public void SetRatio(float ratio)
    {
        SetValue(Mathf.Ceil(Mathf.Clamp01(ratio) * _pips.Length));
    }
}
