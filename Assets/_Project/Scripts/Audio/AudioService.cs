using System.Collections.Generic;
using ScrapSwarm.Core;
using ScrapSwarm.Save;
using UnityEngine;

namespace ScrapSwarm.Audio
{
    /// <summary>
    /// Plays every sound in the game. Lives on the persistent [Services] object, so a click that loads a scene
    /// still finishes, and volumes follow the Settings screen.
    /// Sound effects share a fixed set of AudioSources (a pool of voices): playing a sound never creates anything.
    /// Each SoundEffect limits its own voices, so dense moments (a vent killing 40 drones) stay readable.
    /// Music has its own two sources: a loop and stings (short jingles).
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        private const int VoiceCount = 24;

        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private readonly SoundEffect[] voiceEffect = new SoundEffect[VoiceCount];
        private readonly float[] voiceEndTime = new float[VoiceCount];

        // When each effect last played, for minInterval. A dictionary only adds entries the first time a sound plays.
        private readonly Dictionary<SoundEffect, float> lastPlayed = new Dictionary<SoundEffect, float>(64);

        private AudioSource music;
        private AudioSource sting;
        private float sfxVolume = 1f;
        private float musicVolume = 1f;
        private float stingScale = 1f;

        private void Awake()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i] = CreateSource(false);
            }

            music = CreateSource(true);
            sting = CreateSource(false);

            // In Awake, not Start: a scene's first sting may play before this object's Start runs.
            ApplySettings(Services.Save.Data.settings);
        }

        private void OnEnable() => GameEvents.OnSettingsChanged += ApplySettings;

        private void OnDisable() => GameEvents.OnSettingsChanged -= ApplySettings;

        /// <summary>Plays a sound effect, unless it's already at its voice limit or played too recently.</summary>
        public void Play(SoundEffect effect, float volumeScale = 1f, float pitchScale = 1f)
        {
            if (effect == null || !effect.HasClips || sfxVolume <= 0f)
            {
                return;
            }

            // Real time: sounds still play (and finish) on frozen screens like the level-up cards.
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(effect, out float last) && now - last < effect.minInterval)
            {
                return;
            }

            // One pass: count this effect's live voices, and find a free voice (or else the one closest to finishing).
            int sameEffect = 0;
            int free = -1;
            int soonest = 0;
            for (int i = 0; i < VoiceCount; i++)
            {
                if (voiceEndTime[i] <= now)
                {
                    if (free < 0)
                    {
                        free = i;
                    }

                    continue;
                }

                if (voiceEffect[i] == effect)
                {
                    sameEffect++;
                }

                if (voiceEndTime[i] < voiceEndTime[soonest])
                {
                    soonest = i;
                }
            }

            if (sameEffect >= effect.maxVoices)
            {
                return;
            }

            int slot = free >= 0 ? free : soonest;
            AudioClip clip = effect.PickClip();
            float pitch = Random.Range(effect.pitchRange.x, effect.pitchRange.y) * pitchScale;

            AudioSource voice = voices[slot];
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = effect.volume * volumeScale * sfxVolume;
            voice.Play();

            voiceEffect[slot] = effect;
            voiceEndTime[slot] = now + clip.length / Mathf.Max(0.01f, pitch); // a lower pitch plays longer
            lastPlayed[effect] = now;
        }

        /// <summary>Starts a music loop, or stops the music if clip is null. The same loop keeps playing across scenes.</summary>
        public void PlayMusic(AudioClip clip)
        {
            if (music.clip == clip && (clip == null || music.isPlaying))
            {
                return;
            }

            music.clip = clip;
            if (clip != null)
            {
                music.Play();
            }
            else
            {
                music.Stop();
            }
        }

        /// <summary>
        /// A short jingle (level-up, victory) at music volume times volumeScale. A new sting replaces one still playing.
        /// </summary>
        public void PlaySting(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null)
            {
                return;
            }

            stingScale = volumeScale;
            sting.volume = musicVolume * stingScale;
            sting.clip = clip;
            sting.Play();
        }

        private void ApplySettings(SettingsData settings)
        {
            sfxVolume = settings.sfxVolume;
            musicVolume = settings.musicVolume;
            music.volume = musicVolume;
            sting.volume = musicVolume * stingScale;
        }

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // 2D: the camera follows the player, so distance-based volume would add nothing
            return source;
        }
    }
}
