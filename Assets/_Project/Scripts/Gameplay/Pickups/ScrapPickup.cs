using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// One piece of scrap on the floor. It has no Update, collider or Rigidbody: ScrapSystem moves every
    /// pickup in a single loop, which is far cheaper than hundreds of Updates or physics triggers.
    /// </summary>
    public class ScrapPickup : MonoBehaviour
    {
        public ScrapSize Size { get; private set; }
        public int Value { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; set; }

        /// <summary>Once inside the magnet radius, a pickup keeps flying to the player even if the player moves away.</summary>
        public bool Attracted { get; set; }

        /// <summary>Current pull speed, which ramps up so pickups start gently and then snap in.</summary>
        public float PullSpeed { get; set; }

        /// <summary>Seconds since it dropped, for the hop when it pops out.</summary>
        public float Age { get; set; }

        public void Begin(ScrapSize size, Vector2 position, Vector2 popVelocity)
        {
            Size = size;
            Value = ScrapValues.Of(size);
            Velocity = popVelocity;
            Attracted = false;
            PullSpeed = 0f;
            Age = 0f;
            SetPosition(position, 0f);
        }

        /// <param name="lift">How far the sprite is drawn above its floor position (the pop-out hop). Gameplay ignores it.</param>
        public void SetPosition(Vector2 position, float lift)
        {
            Position = position;
            transform.position = new Vector3(position.x, position.y + lift, 0f);
        }
    }
}
