using UnityEngine;
using UnityEngine.UI;

public class OffScreenIndicator : MonoBehaviour
{
    [SerializeField] private RectTransform _icon;
    [SerializeField] private Image _iconImage;
    [SerializeField] private float _margin = 50f;

    private Transform _target;
    private RectTransform _canvasRect;
    private Camera _camera;

    public void Setup(Transform target, RectTransform canvasRect, Camera camera)
    {
        _target = target;
        _canvasRect = canvasRect;
        _camera = camera;

        var character = target.GetComponent<Character>();
        if (character != null)
        {
            var jobId = character.JobId.Value.ToString();
            JobData jobData = GameDataManager.Instance.GetData<JobData>(jobId);
            _iconImage.sprite = jobData.JobFaceIcon;
        }
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        Vector3 screenPos = _camera.WorldToScreenPoint(_target.position);
        bool isOnScreen = screenPos.z >= 0f &&
                           screenPos.x >= 0f && screenPos.x <= Screen.width &&
                           screenPos.y >= 0f && screenPos.y <= Screen.height;

        _icon.gameObject.SetActive(!isOnScreen);
        if (isOnScreen)
            return;

        Vector2 screenCenter = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 clampedScreenPos = ClampToScreenEdge(screenPos, screenCenter, screenCenter, _margin);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, clampedScreenPos, null, out Vector2 localPos);
        _icon.anchoredPosition = localPos;
    }

    private static Vector2 ClampToScreenEdge(Vector2 screenPoint, Vector2 center, Vector2 halfSize, float margin)
    {
        Vector2 dir = screenPoint - center;
        if (dir == Vector2.zero)
            dir = Vector2.up;

        float w = halfSize.x - margin;
        float h = halfSize.y - margin;

        float scaleX = Mathf.Abs(dir.x) > 0.0001f ? w / Mathf.Abs(dir.x) : float.MaxValue;
        float scaleY = Mathf.Abs(dir.y) > 0.0001f ? h / Mathf.Abs(dir.y) : float.MaxValue;
        float scale = Mathf.Min(scaleX, scaleY);

        return center + dir * scale;
    }
}