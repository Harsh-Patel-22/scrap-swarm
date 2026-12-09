using ScrapSwarm.Gameplay;
using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>Design data for one enemy type. The prefab gives the look and physics; this gives the numbers.</summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Enemy", fileName = "NewEnemy")]
    public class EnemyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Enemy prefab;

        public float maxHp = 20f;

        [Tooltip("Units per second.")]
        public float moveSpeed = 2.5f;

        [Tooltip("Damage dealt to the player on touch.")]
        public float contactDamage = 10f;

        [Tooltip("Size of the death explosion. 1 = a Drone; the Titan uses about 4.")]
        public float explosionSize = 1f;

        [Header("Scrap drop")]
        public ScrapSize drop = ScrapSize.Small;

        [Tooltip("A bigger drop that sometimes replaces the normal one.")]
        public ScrapSize rareDrop = ScrapSize.Medium;

        [Range(0f, 1f)] public float rareDropChance = 0.05f;

        /// <summary>Rolls this enemy's drop. Uses UnityEngine.Random (gameplay randomness doesn't need a seed).</summary>
        public ScrapSize RollDrop() => Random.value < rareDropChance ? rareDrop : drop;
    }
}
