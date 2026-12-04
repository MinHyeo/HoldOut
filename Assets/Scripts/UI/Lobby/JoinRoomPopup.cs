using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class JoinRoomPopup : UIBase
{
    [SerializeField] private TMP_InputField _hiddenInput;
    [SerializeField] private TextMeshProUGUI[] _digitTexts;
    [SerializeField] private Image[] _digitBoxs;
    [SerializeField] private Sprite _activeBox;
    [SerializeField] private Sprite _inactiveBox;

    [SerializeField] private UIButton _enterButton;
    [SerializeField] private UIButton _exitButton;

    [SerializeField] private ErrorMessageText _errorMessagText;

    private string _name = string.Empty;

    private void OnEnable()
    {
        _hiddenInput.text = string.Empty;
        _hiddenInput.characterLimit = _digitTexts.Length;
        _hiddenInput.contentType = TMP_InputField.ContentType.Alphanumeric;
        _hiddenInput.onValueChanged.AddListener(HandleValueChanged);
        _hiddenInput.ActivateInputField();
        Refresh();

        _enterButton.BindOnClickButtonEvent(OnClickEnterButton);
        _exitButton.BindOnClickButtonEvent(OnClickExitButton);
    }

    private void OnDisable()
    {
        _hiddenInput.onValueChanged.RemoveListener(HandleValueChanged);

        _enterButton.UnBindOnClickButtonEvent(OnClickEnterButton);
        _exitButton.UnBindOnClickButtonEvent(OnClickExitButton);
    }

    private void HandleValueChanged(string value)
    {
        string upper = value.ToUpper();
        if (upper != value)
        {
            _hiddenInput.text = upper;
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        string value = _hiddenInput.text;
        for(int i = 0; i < _digitTexts.Length; i++)
        {
            _digitTexts[i].text = i < value.Length ? value[i].ToString() : string.Empty;
            _digitBoxs[i].sprite = i == value.Length ? _activeBox : _inactiveBox;
        }
    }

    public void OpenJoinRoomPopup(string name)
    {
        _name = name;
    }

    private async void OnClickEnterButton()
    {
        string joinCode = _hiddenInput.text;

        if(await LobbyManager.Instance.JoinRoomByCode(joinCode, _name))
        {
            UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.LobbyView);
            UIManager.Instance.CloseUI(UIRootType.PopupUI, UIType.JoinRoomPopup);
            UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.RoomView);
        }
        else
        {
            Debug.LogWarning("방 입장 실패");
            _errorMessagText.Show("Not Find Room");
        }
    }

    private void OnClickExitButton()
    {
        UIManager.Instance.CloseUI(UIRootType.PopupUI, UIType.JoinRoomPopup);
    }
}
