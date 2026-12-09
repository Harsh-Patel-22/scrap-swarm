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
    }
}
