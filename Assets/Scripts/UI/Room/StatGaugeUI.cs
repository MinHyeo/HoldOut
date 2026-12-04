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
}
