using UnityEngine;

namespace ScrapSwarm.Audio
{
    /// <summary>
    /// One sound as data: a few interchangeable clips plus how it may be played (volume, random pitch, how many
    /// copies at once, how often). Tuning a sound means editing this asset, not code.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Sound Effect", fileName = "Sfx_New")]
    public class SoundEffect : ScriptableObject
    {
        [Tooltip("One is picked at random each time, so repeated sounds don't all sound the same.")]
        public AudioClip[] clips;

        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Random pitch range per play. Spec: 0.9–1.1.")]
        public Vector2 pitchRange = new Vector2(0.9f, 1.1f);

        [Tooltip("At most this many copies at once. Stops 300 explosions from becoming one deafening noise.")]
        [Min(1)] public int maxVoices = 4;

        [Tooltip("Ignore plays closer together than this, in seconds.")]
        [Min(0f)] public float minInterval = 0.03f;

        public bool HasClips => clips != null && clips.Length > 0;

        public AudioClip PickClip() => clips[Random.Range(0, clips.Length)];
    }
}
