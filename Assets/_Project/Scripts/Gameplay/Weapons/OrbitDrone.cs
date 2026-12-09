using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// One orbiting drone. A Kinematic Rigidbody2D trigger on the PlayerProjectile layer: moved with MovePosition
    /// so physics sees it travel (and fires trigger events), and interpolated so it looks smooth between physics steps.
    /// It hits an enemy once per pass (OnTriggerEnter), which is the natural "damage on contact" rate for a circling drone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class OrbitDrone : MonoBehaviour
    {
        private Rigidbody2D body;
        private OrbitDronesWeapon owner;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        public void Init(OrbitDronesWeapon weapon)
        {
            owner = weapon;
        }

        public void MoveTo(Vector2 position)
        {
            body.MovePosition(position);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (owner != null && other.TryGetComponent(out Enemy enemy))
            {
                owner.HitEnemy(enemy);
            }
        }
    }
}
