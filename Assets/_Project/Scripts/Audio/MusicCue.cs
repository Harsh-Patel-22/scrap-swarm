using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Audio
{
    /// <summary>
    /// A scene's music: an optional loop and a sting played when the scene starts.
    /// The imported Kenney packs have no music loops, so the scenes use jingles as stings (spec 7's fallback);
    /// dropping a loop into the field is all it takes to add one.
    /// </summary>
    public class MusicCue : MonoBehaviour
    {
        [Tooltip("Optional. Left empty, any music from the last scene stops.")]
        [SerializeField] private AudioClip loop;

        [Tooltip("Optional jingle when the scene starts.")]
        [SerializeField] private AudioClip startSting;

        [SerializeField, Range(0f, 1f)] private float stingVolume = 0.5f;

        private void Start()
        {
            Services.Audio.PlayMusic(loop);
            Services.Audio.PlaySting(startSting, stingVolume);
        }
    }
}
