using UnityEngine;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Gestor centralizado de audio para ANDES-SIM Escenario 4:
    /// reproduce SFX táctiles, alertas forenses, eventos de red SWIFT y ambiente SOC nocturno.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;

        const string PrefMuteKey = "ANDESSIM_ORD36_MUTE";

        [Header("Clips SFX")]
        public AudioClip sfxScanLock;
        public AudioClip sfxUiClick;
        public AudioClip sfxClassifyOk;
        public AudioClip sfxClassifyErr;
        public AudioClip sfxTypoAlert;
        public AudioClip sfxSwiftSend;
        public AudioClip sfxBreachAlarm;
        public AudioClip sfxShieldBlock;
        public AudioClip sfxPrinterJam;

        [Header("Ambiente SOC")]
        public AudioClip ambSocLoop;

        [Range(0f, 1f)] public float sfxVolume = 0.78f;
        [Range(0f, 1f)] public float ambientVolume = 0.16f;

        AudioSource _sfxSource;
        AudioSource _ambSource;
        bool _muted;

        public bool IsMuted => _muted;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambSource = gameObject.AddComponent<AudioSource>();
            _ambSource.playOnAwake = false;
            _ambSource.loop = true;
            _ambSource.spatialBlend = 0f;

            _muted = PlayerPrefs.GetInt(PrefMuteKey, 0) == 1;
            ApplyVolumes();

            if (ambSocLoop != null)
            {
                _ambSource.clip = ambSocLoop;
                _ambSource.Play();
            }
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void ToggleMute()
        {
            _muted = !_muted;
            PlayerPrefs.SetInt(PrefMuteKey, _muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
            if (!_muted) PlayClick();
        }

        void ApplyVolumes()
        {
            if (_sfxSource) _sfxSource.mute = _muted;
            if (_ambSource)
            {
                _ambSource.mute = _muted;
                _ambSource.volume = ambientVolume;
            }
        }

        void PlayOne(AudioClip clip, float volScale = 1f)
        {
            if (_muted || clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip, sfxVolume * volScale);
        }

        public void PlayScanLock() => PlayOne(sfxScanLock, 0.95f);
        public void PlayClick() => PlayOne(sfxUiClick, 0.75f);
        public void PlayClassifyResult(bool correct) => PlayOne(correct ? sfxClassifyOk : sfxClassifyErr, 0.9f);
        public void PlayTypoAlert() => PlayOne(sfxTypoAlert, 1.0f);
        public void PlaySwiftSend() => PlayOne(sfxSwiftSend, 0.65f);
        public void PlayBreachAlarm() => PlayOne(sfxBreachAlarm, 0.85f);
        public void PlayShieldBlock() => PlayOne(sfxShieldBlock, 0.85f);
        public void PlayPrinterJam() => PlayOne(sfxPrinterJam, 0.75f);
    }
}
