using System;
using UnityEngine;

// 소리 파일 연결표. Assets/Resources/Sound/SoundLibrary 에셋의 Inspector에서 클립을 끌어다 넣는다.
// 클립이 비어 있는 항목은 재생하지 않는다.
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "HoldOut/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class SfxEntry
    {
        public SfxType Type;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("같은 소리를 다시 재생하기까지의 최소 간격(초). 몬스터 피격처럼 한꺼번에 많이 나는 소리가 겹쳐 시끄러워지는 것을 막는다.")]
        public float MinInterval = 0.05f;
    }

    [Serializable]
    public class BgmEntry
    {
        public BgmType Type;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 0.6f;
    }

    [SerializeField] private SfxEntry[] _sfx = Array.Empty<SfxEntry>();
    [SerializeField] private BgmEntry[] _bgm = Array.Empty<BgmEntry>();

    public SfxEntry GetSfx(SfxType type)
    {
        foreach (var entry in _sfx)
        {
            if (entry.Type == type)
                return entry;
        }
        return null;
    }

    public BgmEntry GetBgm(BgmType type)
    {
        foreach (var entry in _bgm)
        {
            if (entry.Type == type)
                return entry;
        }
        return null;
    }
}
