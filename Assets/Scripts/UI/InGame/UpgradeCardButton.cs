using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 레벨업 카드 한 장. 데이터(StatUpdateData)와 내 업그레이드 상태로 내용을 채우고,
// 선택/흐림/호버 상태에 따라 크기와 투명도를 부드럽게 바꾼다.
public class UpgradeCardButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum CardState { Normal, Selected, Dimmed }

    [SerializeField] private UIButton _button;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private UnityEngine.UI.Image _headerImage;
    [SerializeField] private UnityEngine.UI.Image _iconImage;
    [SerializeField] private TextMeshProUGUI _iconFallbackText;   // 아이콘 스프라이트가 없을 때 대신 보여주는 글자
    [SerializeField] private GameObject _badge;
    [SerializeField] private TextMeshProUGUI _badgeText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _percentText;
    [SerializeField] private TextMeshProUGUI _detailText;
    [SerializeField] private GameObject _selectedGlow;
    [SerializeField] private UnityEngine.UI.Image _dimOverlay;    // 다른 카드를 골랐을 때 덮는 어두운 막

    [Header("연출")]
    [SerializeField] private float _hoverScale = 1.04f;
    [SerializeField] private float _selectedScale = 1.05f;
    [SerializeField] private float _dimmedScale = 0.96f;
    [SerializeField] private float _dimmedOverlayAlpha = 0.6f;
    [SerializeField] private float _animSpeed = 14f;

    // 지금 글꼴(둥근미소 SDF, Static 아틀라스)에 '→'(U+2192)가 없어서 대신 쓰는 화살표.
    // 글꼴 아틀라스에 '→'를 추가하면 "→"로 바꾸면 된다.
    private const string Arrow = ">";

    private StatType _statType;
    private CardState _state;
    private bool _hovered;
    private float _appearDelay;

    public StatType StatType => _statType;
    public event Action<StatType> OnClickUpgradeCard;

    private void OnEnable()
    {
        _button.BindOnClickButtonEvent(OnClickCard);
    }

    private void OnDisable()
    {
        _button.UnBindOnClickButtonEvent(OnClickCard);
        _hovered = false;
    }

    public void SetUpgradeCard(StatUpdateData data, StatUpgradeState state)
    {
        _statType = data.StatType;

        if (data.HeaderSprite != null)
        {
            _headerImage.sprite = data.HeaderSprite;
            _headerImage.color = Color.white;
        }
        else
        {
            _headerImage.color = data.ThemeColor;
        }
        bool hasIcon = data.Icon != null;
        _iconImage.gameObject.SetActive(hasIcon);
        _iconImage.sprite = data.Icon;
        if (_iconFallbackText != null)
        {
            _iconFallbackText.gameObject.SetActive(hasIcon == false);
            _iconFallbackText.text = data.StatLabel;
        }

        _badgeText.text = state.Count <= 0 ? "NEW" : $"Lv {state.Count} {Arrow} {state.Count + 1}";
        _nameText.text = data.UpgradeName;
        _percentText.text = $"+{data.Percent:0.#}%";

        float current = 100f + state.BonusPercent;
        float next = current + data.Percent;
        _detailText.text = $"{data.StatLabel} <b>{current:0.#}%</b> {Arrow} <b>{next:0.#}%</b>";
    }

    // 창이 열릴 때 delay초 뒤에 커지면서 나타난다
    public void PlayAppear(float delay)
    {
        _appearDelay = delay;
        transform.localScale = Vector3.one * 0.85f;
        _canvasGroup.alpha = 0f;
    }

    public void SetState(CardState state)
    {
        _state = state;
        _selectedGlow.SetActive(state == CardState.Selected);
        _button.SetInteractable(state == CardState.Normal);
        _canvasGroup.blocksRaycasts = state == CardState.Normal;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (_appearDelay > 0f)
        {
            _appearDelay -= dt;
            return;
        }

        float targetScale = _state switch
        {
            CardState.Selected => _selectedScale,
            CardState.Dimmed => _dimmedScale,
            _ => _hovered ? _hoverScale : 1f
        };
        float t = 1f - Mathf.Exp(-_animSpeed * dt);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, t);
        _canvasGroup.alpha = Mathf.Lerp(_canvasGroup.alpha, 1f, t);

        // 카드 전체를 반투명하게 하면 테두리가 비쳐 보이므로, 위에 어두운 막을 덮는다
        if (_dimOverlay != null)
        {
            var color = _dimOverlay.color;
            color.a = Mathf.Lerp(color.a, _state == CardState.Dimmed ? _dimmedOverlayAlpha : 0f, t);
            _dimOverlay.color = color;
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
    public void OnPointerExit(PointerEventData eventData) => _hovered = false;

    private void OnClickCard()
    {
        OnClickUpgradeCard?.Invoke(_statType);
    }
}
