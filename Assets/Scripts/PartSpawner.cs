using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class PartSpawner : MonoBehaviour
    {
        [SerializeField]
        private CarPart[] partPrefabs;

        [SerializeField, Min(0.1f)]
        private float spawnInterval = 2.5f;

        [SerializeField, Min(0f)]
        private float initialDelay = 0.5f;

        [SerializeField, Min(0)]
        private int sequenceOffset;

        private float nextSpawnTime;
        private int spawnIndex;
        private bool spawningEnabled = true;

        private void OnEnable()
        {
            int prefabCount = partPrefabs != null ? partPrefabs.Length : 0;
            spawnIndex = prefabCount > 0 ? sequenceOffset % prefabCount : 0;
            nextSpawnTime = Time.time + initialDelay;
        }

        private void Update()
        {
            if (!spawningEnabled || Time.time < nextSpawnTime)
            {
                return;
            }

            SpawnNextPart();
            nextSpawnTime = Time.time + spawnInterval;
        }

        public void StopSpawning()
        {
            spawningEnabled = false;
        }

        private void SpawnNextPart()
        {
            if (partPrefabs == null || partPrefabs.Length == 0)
            {
                return;
            }

            CarPart prefab = partPrefabs[spawnIndex];
            if (prefab != null)
            {
                Instantiate(prefab, transform.position, Quaternion.identity);
            }

            spawnIndex = (spawnIndex + 1) % partPrefabs.Length;
        }

        private void OnValidate()
        {
            spawnInterval = Mathf.Max(0.1f, spawnInterval);
            initialDelay = Mathf.Max(0f, initialDelay);
            sequenceOffset = Mathf.Max(0, sequenceOffset);
        }
    }
}
