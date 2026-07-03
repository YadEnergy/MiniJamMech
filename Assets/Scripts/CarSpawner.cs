using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class CarSpawner : MonoBehaviour
    {
        [SerializeField]
        private CarController[] carPrefabs;

        [SerializeField]
        private Transform spawnPoint;

        [SerializeField, Min(0f)]
        private float delayBeforeNextCar = 2f;

        [SerializeField]
        private bool spawnOnStart = true;

        private CarController activeCar;
        private float nextSpawnTime;
        private bool waitingToSpawn;
        private bool spawningEnabled = true;

        public CarController ActiveCar => activeCar;

        private void Start()
        {
            if (spawnOnStart && spawningEnabled)
            {
                SpawnRandomCar();
            }
        }

        private void Update()
        {
            if (spawningEnabled
                && activeCar == null
                && waitingToSpawn
                && Time.time >= nextSpawnTime)
            {
                SpawnRandomCar();
            }
        }

        public void NotifyCarExited(CarController car)
        {
            if (car == null || car != activeCar)
            {
                return;
            }

            car.PrepareForExit();
            Destroy(car.gameObject);
            activeCar = null;
            waitingToSpawn = spawningEnabled;
            if (spawningEnabled)
            {
                nextSpawnTime = Time.time + delayBeforeNextCar;
            }
        }

        public void StopSpawning()
        {
            spawningEnabled = false;
            waitingToSpawn = false;
        }

        private void SpawnRandomCar()
        {
            if (!spawningEnabled
                || activeCar != null
                || spawnPoint == null
                || carPrefabs == null
                || carPrefabs.Length == 0)
            {
                return;
            }

            int prefabIndex = Random.Range(0, carPrefabs.Length);
            CarController prefab = carPrefabs[prefabIndex];
            if (prefab == null)
            {
                waitingToSpawn = true;
                nextSpawnTime = Time.time + delayBeforeNextCar;
                return;
            }

            activeCar = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
            activeCar.SetAsActiveCar();
            waitingToSpawn = false;
        }

        private void OnValidate()
        {
            delayBeforeNextCar = Mathf.Max(0f, delayBeforeNextCar);
        }
    }
}
