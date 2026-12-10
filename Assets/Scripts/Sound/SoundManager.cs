using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 배경음악과 효과음을 재생한다. 씬에 따로 둘 필요 없이 게임 시작 시 자동으로 만들어진다.
// 소리는 각자의 화면에서 로컬로만 재생한다 (네트워크로 보내지 않음). 모두가 들어야 하는 소리는
// 이미 모든 클라이언트에서 실행되는 RPC / NetworkVariable 변경 콜백 안에서 SoundManager.Play를 부른다.
public class SoundManager : MonoBehaviour
{
    private const string LibraryPath = "Sound/SoundLibrary";
    private const int SfxChannelCount = 16;
    private const float BgmFadeDuration = 0.6f;

    public static SoundManager Instance { get; private set; }

    private SoundLibrary _library;
    private AudioSource _bgmSource;
    private readonly List<AudioSource> _sfxSources = new();
    private int _nextSfxIndex;
    private readonly Dictionary<SfxType, float> _lastPlayTime = new();

    private BgmType _currentBgm = BgmType.None;
    private float _currentBgmVolume = 1f;
    private Coroutine _bgmFade;

    private float _bgmVolume = 1f;
    private float _sfxVolume = 1f;

    // 버튼 클릭 감지용
    private PointerEventData _pointerData;
    private readonly List<RaycastResult> _raycastResults = new();

    public float BgmVolume
    {
        get => _bgmVolume;
        set
        {
            _bgmVolume = Mathf.Clamp01(value);
            if (_bgmFade == null && _bgmSource != null)
                _bgmSource.volume = _currentBgmVolume * _bgmVolume;
        }
    }

    public float SfxVolume
    {
        get => _sfxVolume;
        set => _sfxVolume = Mathf.Clamp01(value);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance != null)
            return;

        var go = new GameObject(nameof(SoundManager));
        DontDestroyOnLoad(go);
        go.AddComponent<SoundManager>();
    }

    // 어디서든 부를 수 있도록 정적 함수로 둔다. SoundManager가 없거나 클립이 비어 있으면 아무것도 하지 않는다.
    public static void Play(SfxType type)
    {
        if (Instance != null)
            Instance.PlaySfx(type);
    }

    public static void PlayBgm(BgmType type)
    {
        if (Instance != null)
            Instance.ChangeBgm(type);
    }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _library = Resources.Load<SoundLibrary>(LibraryPath);
        if (_library == null)
            Debug.LogWarning($"[SoundManager] Resources/{LibraryPath} 에셋이 없어 소리를 재생하지 않습니다.");

        _bgmSource = gameObject.AddComponent<AudioSource>();
        _bgmSource.loop = true;
        _bgmSource.playOnAwake = false;

        for (int i = 0; i < SfxChannelCount; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            _sfxSources.Add(source);
        }
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.MatchState.Phase.OnValueChanged += HandlePhaseChanged;

        if (LobbyManager.Instance != null)
            LobbyManager.Instance.OnUnexpectedDisconnect += HandleUnexpectedDisconnect;

        ChangeBgm(BgmType.Lobby);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (GameManager.Instance != null)
            GameManager.Instance.MatchState.Phase.OnValueChanged -= HandlePhaseChanged;

        if (LobbyManager.Instance != null)
            LobbyManager.Instance.OnUnexpectedDisconnect -= HandleUnexpectedDisconnect;

        Instance = null;
    }

    private void Update()
    {
        DetectButtonClick();
    }

    private void HandlePhaseChanged(GamePhase previous, GamePhase current)
    {
        switch (current)
        {
            case GamePhase.InGame:
                ChangeBgm(BgmType.InGame);
                break;
            case GamePhase.Result:
                ChangeBgm(BgmType.Result);
                break;
            default:
                ChangeBgm(BgmType.Lobby);
                break;
        }
    }

    private void HandleUnexpectedDisconnect() => ChangeBgm(BgmType.Lobby);

    private void PlaySfx(SfxType type)
    {
        var entry = _library != null ? _library.GetSfx(type) : null;
        if (entry == null || entry.Clip == null)
            return;

        // 같은 소리가 너무 촘촘하게 겹치지 않게 한다
        float now = Time.unscaledTime;
        if (_lastPlayTime.TryGetValue(type, out float last) && now - last < entry.MinInterval)
            return;
        _lastPlayTime[type] = now;

        // 채널을 돌아가며 쓴다. 다 차면 가장 오래된 소리를 끊고 재생한다
        var source = _sfxSources[_nextSfxIndex];
        _nextSfxIndex = (_nextSfxIndex + 1) % _sfxSources.Count;
        source.Stop();
        source.clip = entry.Clip;
        source.volume = entry.Volume * _sfxVolume;
        source.Play();
    }

    private void ChangeBgm(BgmType type)
    {
        if (type == _currentBgm)
            return;
        _currentBgm = type;

        var entry = _library != null ? _library.GetBgm(type) : null;
        AudioClip clip = entry != null ? entry.Clip : null;
        float volume = entry != null ? entry.Volume : 0f;

        if (_bgmFade != null)
            StopCoroutine(_bgmFade);
        _bgmFade = StartCoroutine(FadeBgm(clip, volume));
    }

    // 지금 곡을 줄인 뒤 새 곡으로 바꿔 키운다. 레벨업 일시정지와 무관하게 실제 시간으로 진행한다
    private IEnumerator FadeBgm(AudioClip clip, float volume)
    {
        float start = _bgmSource.volume;
        for (float t = 0f; t < BgmFadeDuration && _bgmSource.isPlaying; t += Time.unscaledDeltaTime)
        {
            _bgmSource.volume = Mathf.Lerp(start, 0f, t / BgmFadeDuration);
            yield return null;
        }

        _bgmSource.Stop();
        _currentBgmVolume = volume;
        if (clip == null)
        {
            _bgmFade = null;
            yield break;
        }

        _bgmSource.clip = clip;
        _bgmSource.volume = 0f;
        _bgmSource.Play();

        float target = volume * _bgmVolume;
        for (float t = 0f; t < BgmFadeDuration; t += Time.unscaledDeltaTime)
        {
            _bgmSource.volume = Mathf.Lerp(0f, target, t / BgmFadeDuration);
            yield return null;
        }
        _bgmSource.volume = target;
        _bgmFade = null;
    }

    // 모든 UI 버튼에 컴포넌트를 붙이지 않고, 클릭한 위치의 버튼을 찾아 클릭음을 낸다
    private void DetectButtonClick()
    {
        var mouse = Mouse.current;
        var eventSystem = EventSystem.current;
        if (mouse == null || eventSystem == null || mouse.leftButton.wasPressedThisFrame == false)
            return;

        _pointerData ??= new PointerEventData(eventSystem);
        _pointerData.position = mouse.position.ReadValue();
        _raycastResults.Clear();
        eventSystem.RaycastAll(_pointerData, _raycastResults);
        if (_raycastResults.Count == 0)
            return;

        GameObject hit = _raycastResults[0].gameObject;

        // 강화 카드는 선택음을 따로 낸다
        if (hit.GetComponentInParent<UpgradeCardButton>() != null)
            return;

        var button = hit.GetComponentInParent<Button>();
        if (button != null && button.IsInteractable())
            PlaySfx(SfxType.ButtonClick);
    }
}
