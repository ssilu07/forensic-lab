using System.Collections;
using UnityEngine;

namespace ForensicLab.Core
{
    /// <summary>
    /// Procedural Web/Mobile-safe audio synthesizer for ForensicLab 3D.
    /// Synthesizes noir ambient pulse and all tactile forensic SFX at runtime.
    /// </summary>
    public class ForensicAudioManager : MonoBehaviour
    {
        public static ForensicAudioManager Instance { get; private set; }

        [Header("Volume Controls")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float ambientVolume = 0.25f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _loopSfxSource;
        private AudioSource _introSource;

        private AudioClip _ambientNoirClip;
        private AudioClip _briefingNoirClip;
        private AudioClip _typewriterTickClip;
        private AudioClip _recoilStingClip;
        private AudioClip _uvClickClip;
        private AudioClip _luminolSprayClip;
        private AudioClip _bunsenRoarClip;
        private AudioClip _micropipetteClip;
        private AudioClip _uvHumClip;
        private AudioClip _evidenceTagClip;
        private AudioClip _evidenceMatchedClip;
        private AudioClip _penaltyClip;
        private AudioClip _caseSolvedClip;
        private AudioClip _laserBeepClip;
        private AudioClip _buttonClickClip;
        private AudioClip _tabSwitchClip;
        private AudioClip _modalOpenClip;
        private AudioClip _modalCloseClip;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            AudioListener.volume = IsMuted ? 0f : 1f;
            SetupSources();
            SynthesizeAllClips();
            StartAmbientPulse();
        }

        private const string PrefMutedKey = "ForensicLab_Muted";

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefMutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        private void SetupSources()
        {
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.volume = ambientVolume * masterVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = sfxVolume * masterVolume;

            _loopSfxSource = gameObject.AddComponent<AudioSource>();
            _loopSfxSource.loop = true;
            _loopSfxSource.playOnAwake = false;
            _loopSfxSource.volume = sfxVolume * masterVolume * 0.55f;

            _introSource = gameObject.AddComponent<AudioSource>();
            _introSource.loop = false;
            _introSource.playOnAwake = false;
            _introSource.volume = Mathf.Clamp01(ambientVolume * 1.45f) * masterVolume;
        }

        private void SynthesizeAllClips()
        {
            _ambientNoirClip = CreateNoirAmbientClip(4.0f);
            _briefingNoirClip = CreateBriefingNoirSynthClip(10.0f);
            _typewriterTickClip = CreateClickClip(0.025f, 1650f, 920f);
            _recoilStingClip = CreateRecoilStingClip(0.85f);
            _uvClickClip = CreateClickClip(0.06f, 1400f, 450f);
            _luminolSprayClip = CreateNoiseBurstClip(0.45f, 0.03f, 0.15f, true);
            _bunsenRoarClip = CreateBunsenRoarClip(1.5f);
            _micropipetteClip = CreateClickClip(0.05f, 2200f, 900f);
            _uvHumClip = CreateHumClip(1.0f, 120f);
            _evidenceTagClip = CreateChordClip(new[] { 880f, 1174.66f }, 0.18f, 0.01f);
            _evidenceMatchedClip = CreateChordClip(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.65f, 0.02f);
            _penaltyClip = CreateChordClip(new[] { 196f, 207.65f }, 0.35f, 0.01f);
            _caseSolvedClip = CreateFanfareClip();
            _laserBeepClip = CreateClickClip(0.08f, 1760f, 1760f);
            _buttonClickClip = CreateTactilePopClip();
            _tabSwitchClip = CreateTabSwooshClip();
            _modalOpenClip = CreateModalChimeClip(true);
            _modalCloseClip = CreateModalChimeClip(false);
        }

        public void StartAmbientPulse()
        {
            if (_ambientSource == null || _ambientNoirClip == null) return;
            _ambientSource.clip = _ambientNoirClip;
            _ambientSource.volume = ambientVolume * masterVolume;
            if (!_ambientSource.isPlaying) _ambientSource.Play();
        }

        public void PlayUVClick() => PlayOneShot(_uvClickClip, 0.85f);
        public void PlayLuminolSpray() => PlayOneShot(_luminolSprayClip, 0.75f);
        public void PlayMicropipetteClick() => PlayOneShot(_micropipetteClip, 0.9f);
        public void PlayEvidenceTagged() => PlayOneShot(_evidenceTagClip, 0.8f);
        public void PlayEvidenceMatched() => PlayOneShot(_evidenceMatchedClip, 0.95f);
        public void PlayPenalty() => PlayOneShot(_penaltyClip, 0.85f);
        public void PlayCaseSolved() => PlayOneShot(_caseSolvedClip, 1.0f);
        public void PlayLaserBeep() => PlayOneShot(_laserBeepClip, 0.65f);
        public void PlayTypewriterTick() => PlayOneShot(_typewriterTickClip, 0.22f);
        public void PlayRecoilSting() => PlayOneShot(_recoilStingClip, 0.9f);
        public void PlayButtonClick() => PlayOneShot(_buttonClickClip, 0.72f);
        public void PlayTabSwitch() => PlayOneShot(_tabSwitchClip, 0.70f);
        public void PlayModalOpen() => PlayOneShot(_modalOpenClip, 0.68f);
        public void PlayModalClose() => PlayOneShot(_modalCloseClip, 0.60f);

        public void PlayBriefingNoirIntro()
        {
            if (_introSource == null || _briefingNoirClip == null) return;
            _introSource.clip = _briefingNoirClip;
            _introSource.volume = Mathf.Clamp01(ambientVolume * 1.6f) * masterVolume;
            _introSource.Stop();
            _introSource.Play();
        }

        public void StopBriefingNoirIntro()
        {
            if (_introSource != null && _introSource.isPlaying)
                _introSource.Stop();
        }

        public void SetBunsenBurnerLoop(bool active)
        {
            SetLoopClip(active ? _bunsenRoarClip : null, 0.45f);
        }

        public void SetUVHumLoop(bool active)
        {
            SetLoopClip(active ? _uvHumClip : null, 0.25f);
        }

        private void SetLoopClip(AudioClip clip, float relativeVol)
        {
            if (_loopSfxSource == null) return;
            if (clip == null)
            {
                if (_loopSfxSource.isPlaying) _loopSfxSource.Stop();
                return;
            }
            if (_loopSfxSource.clip != clip || !_loopSfxSource.isPlaying)
            {
                _loopSfxSource.clip = clip;
                _loopSfxSource.volume = sfxVolume * masterVolume * relativeVol;
                _loopSfxSource.Play();
            }
        }

        private void PlayOneShot(AudioClip clip, float scale)
        {
            if (_sfxSource == null || clip == null) return;
            _sfxSource.PlayOneShot(clip, sfxVolume * masterVolume * scale);
        }

        private static AudioClip CreateNoirAmbientClip(float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float subBass = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.35f;
                float fifth = Mathf.Sin(2f * Mathf.PI * 82.41f * t) * 0.18f * pulse;
                float pad = Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.08f * (1f - pulse * 0.5f);
                data[i] = Mathf.Clamp((subBass + fifth + pad) * 0.65f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("NoirAmbient", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClickClip(float duration, float startFreq, float endFreq)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Pow(1f - norm, 3f);
                data[i] = Mathf.Sin(phase) * env * 0.7f;
            }
            AudioClip clip = AudioClip.Create("ClickSFX", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurstClip(float duration, float attack, float release, bool highPass)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(1337);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = 1f;
                if (t < attack) env = t / attack;
                else if (t > duration - release) env = Mathf.Max(0f, (duration - t) / release);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sample = highPass ? (white - prev) * 0.5f : (white + prev) * 0.5f;
                prev = white;
                data[i] = Mathf.Clamp(sample * env * 0.55f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("SprayNoise", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBunsenRoarClip(float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(4242);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.92f + white * 0.08f;
                float t = (float)i / SampleRate;
                float rumble = Mathf.Sin(2f * Mathf.PI * 65f * t) * 0.15f;
                data[i] = Mathf.Clamp((lp * 1.8f + rumble) * 0.6f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("BunsenRoar", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHumClip(float duration, float freq)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float h1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float h2 = Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.3f;
                data[i] = (h1 + h2) * 0.25f;
            }
            AudioClip clip = AudioClip.Create("UVHum", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(float[] freqs, float duration, float attack)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;
                float env = t < attack ? (t / attack) : Mathf.Pow(1f - norm, 1.8f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                }
                data[i] = Mathf.Clamp((sum / freqs.Length) * env * 0.75f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ChordSFX", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFanfareClip()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float noteDur = 0.16f;
            float totalDur = notes.Length * noteDur + 0.55f;
            int samples = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float val = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * noteDur;
                    if (t >= start)
                    {
                        float localT = t - start;
                        float env = Mathf.Exp(-localT * 3.5f);
                        val += Mathf.Sin(2f * Mathf.PI * notes[n] * localT) * env * 0.35f;
                    }
                }
                data[i] = Mathf.Clamp(val, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("CaseSolvedFanfare", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBriefingNoirSynthClip(float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(707);
            float lpNoise = 0f;

            // Moody D-minor noir progression: Dm9 -> Bbmaj7 -> Gm7 -> A7sus4
            float[] bassFreqs = { 73.42f, 58.27f, 49.00f, 55.00f };
            float[] pad1Freqs = { 146.83f, 174.61f, 196.00f, 164.81f };
            float[] pad2Freqs = { 220.00f, 220.00f, 233.08f, 220.00f };
            float[] bellNotes = { 440.0f, 349.23f, 392.00f, 329.63f, 293.66f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = t / duration;

                // Fade in 0.6s, fade out last 1.2s
                float masterEnv = 1f;
                if (t < 0.6f) masterEnv = t / 0.6f;
                else if (t > duration - 1.2f) masterEnv = Mathf.Max(0f, (duration - t) / 1.2f);

                int chordIdx = Mathf.Clamp(Mathf.FloorToInt(norm * 4f), 0, 3);
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.75f * t);

                float sub = Mathf.Sin(2f * Mathf.PI * bassFreqs[chordIdx] * t) * 0.34f;
                float pad = (Mathf.Sin(2f * Mathf.PI * pad1Freqs[chordIdx] * t)
                           + Mathf.Sin(2f * Mathf.PI * (pad1Freqs[chordIdx] * 1.004f) * t)) * 0.12f * pulse;
                float fifth = Mathf.Sin(2f * Mathf.PI * pad2Freqs[chordIdx] * t) * 0.09f;

                // Sparse noir Rhodes/bell chime every 2.0s
                float bell = 0f;
                int bellIdx = Mathf.FloorToInt(t / 2.0f);
                if (bellIdx < bellNotes.Length)
                {
                    float localT = t - bellIdx * 2.0f;
                    float bellEnv = Mathf.Exp(-localT * 2.4f);
                    bell = Mathf.Sin(2f * Mathf.PI * bellNotes[bellIdx] * localT) * bellEnv * 0.14f;
                }

                // Subtle warm tape hiss
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.85f + white * 0.15f;

                data[i] = Mathf.Clamp((sub + pad + fifth + bell + lpNoise * 0.035f) * masterEnv * 0.75f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("BriefingNoirSynth", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateRecoilStingClip(float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 4.2f);
                float sweep = Mathf.Lerp(130f, 52f, Mathf.Clamp01(t / 0.35f));
                float low = Mathf.Sin(2f * Mathf.PI * sweep * t) * 0.55f;
                float dissonance = (Mathf.Sin(2f * Mathf.PI * 233.08f * t) + Mathf.Sin(2f * Mathf.PI * 246.94f * t)) * 0.22f;
                data[i] = Mathf.Clamp((low + dissonance) * env * 0.8f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("RecoilSting", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTactilePopClip()
        {
            const float duration = 0.048f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                // Crisp upward-then-downward bubble/mechanical pop
                float freq = norm < 0.28f
                    ? Mathf.Lerp(520f, 1350f, norm / 0.28f)
                    : Mathf.Lerp(1350f, 680f, (norm - 0.28f) / 0.72f);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Pow(1f - norm, 2.4f);
                float transient = i < 90 ? (1f - i / 90f) * 0.25f : 0f;
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * env * 0.72f) + transient, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("UIButtonPop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTabSwooshClip()
        {
            const float duration = 0.095f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(909);
            float prev = 0f;
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float env = norm < 0.15f ? (norm / 0.15f) : Mathf.Pow(1f - norm, 2.2f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = (white - prev) * 0.45f;
                prev = white;

                float tickFreq = Mathf.Lerp(1100f, 1780f, norm);
                phase += 2f * Mathf.PI * tickFreq / SampleRate;
                float tick = Mathf.Sin(phase) * Mathf.Exp(-norm * 10f) * 0.48f;
                data[i] = Mathf.Clamp((hp * 0.32f + tick) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("UITabSwitch", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateModalChimeClip(bool opening)
        {
            float duration = opening ? 0.19f : 0.14f;
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(opening ? 313 : 414);
            float lp = 0f;
            float f1 = opening ? 587.33f : 783.99f;
            float f2 = opening ? 880.00f : 523.25f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;
                float env = norm < 0.08f ? (norm / 0.08f) : Mathf.Pow(1f - norm, 1.9f);

                float tone1 = Mathf.Sin(2f * Mathf.PI * f1 * t) * Mathf.Exp(-norm * 3.0f);
                float tone2Start = opening ? 0.25f : 0.18f;
                float tone2 = norm >= tone2Start
                    ? Mathf.Sin(2f * Mathf.PI * f2 * (t - tone2Start * duration)) * Mathf.Exp(-(norm - tone2Start) * 3.5f)
                    : 0f;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.80f + white * 0.20f;
                float whoosh = lp * 0.18f * (1f - norm);

                data[i] = Mathf.Clamp(((tone1 * 0.38f + tone2 * 0.42f) + whoosh) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(opening ? "UIModalOpen" : "UIModalClose", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
