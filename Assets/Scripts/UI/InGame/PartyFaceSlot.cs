using UnityEngine;

// 레벨업 화면 아래 "동료 선택 대기" 줄의 플레이어 얼굴 한 칸
public class PartyFaceSlot : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Image _faceImage;
    [SerializeField] private GameObject _checkMark;
    [SerializeField] private Color _waitingTint = new Color(0.55f, 0.55f, 0.6f, 1f);

    public void SetSlot(Sprite face, bool hasChosen)
    {
        gameObject.SetActive(true);
        _faceImage.sprite = face;
        _faceImage.enabled = face != null;
        _faceImage.color = hasChosen ? Color.white : _waitingTint;
        _checkMark.SetActive(hasChosen);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
