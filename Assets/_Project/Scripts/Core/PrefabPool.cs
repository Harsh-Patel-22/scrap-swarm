using UnityEngine;
using UnityEngine.Pool;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// A pool of prefab instances, built on Unity's ObjectPool. Bullets and enemies are reused instead of
    /// Instantiate/Destroy, which would allocate and cause GC spikes during play.
    /// Pooled objects are switched on when taken and off when returned.
    /// </summary>
    public class PrefabPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform root;
        private readonly ObjectPool<T> pool;

        public int CountActive => pool.CountActive;

        public PrefabPool(T prefab, int prewarmCount, int maxSize)
        {
            this.prefab = prefab;

            // One parent per pool keeps the Hierarchy tidy. It belongs to the current scene, so it goes away with it.
            root = new GameObject("Pool: " + prefab.name).transform;

            pool = new ObjectPool<T>(
                Create,
                OnTake,
                OnReturn,
                OnDestroyItem,
                // The double-release check scans the pool on every release: useful while developing, wasteful in a build.
                collectionCheck: Application.isEditor,
                defaultCapacity: prewarmCount,
                maxSize: Mathf.Max(maxSize, prewarmCount));

            Prewarm(prewarmCount);
        }

        public T Get() => pool.Get();

        public void Release(T item) => pool.Release(item);

        private void Prewarm(int count)
        {
            // Create everything at scene load, so the first big wave doesn't pay the Instantiate cost mid-fight.
            var items = new T[count]; // one-off allocation at load time, not per frame
            for (int i = 0; i < count; i++)
            {
                items[i] = pool.Get();
            }

            for (int i = 0; i < count; i++)
            {
                pool.Release(items[i]);
            }
        }

        private T Create()
        {
            T item = Object.Instantiate(prefab, root);
            item.gameObject.SetActive(false);
            return item;
        }

        private static void OnTake(T item) => item.gameObject.SetActive(true);

        private static void OnReturn(T item) => item.gameObject.SetActive(false);

        private static void OnDestroyItem(T item)
        {
            // Called when more items come back than maxSize allows.
            if (item != null)
            {
                Object.Destroy(item.gameObject);
            }
        }
    }
}
