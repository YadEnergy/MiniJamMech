using System.Collections.Generic;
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

        [SerializeField]
        private ConveyorBelt carConveyor;

        [SerializeField]
        private SpriteRenderer playerRenderer;

        [Header("Spawn Timing")]
        [SerializeField, Min(0.1f)]
        private float initialSpawnInterval = 20f;

        [SerializeField, Min(0.1f)]
        private float intervalDecreaseEverySeconds = 60f;

        [SerializeField, Min(0f)]
        private float intervalDecreaseAmount = 1f;

        [SerializeField, Min(0.1f)]
        private float minimumSpawnInterval = 10f;

        [SerializeField]
        private bool spawnOnStart = true;

        private readonly HashSet<CarController> activeCars = new HashSet<CarController>();
        private float currentSpawnInterval;
        private float elapsedGameTime;
        private float nextIntervalDecreaseTime;
        private float timeSinceLastSpawn;
        private bool spawningEnabled = true;

        public int ActiveCarCount => activeCars.Count;
        public float CurrentSpawnInterval => currentSpawnInterval;

        private void Awake()
        {
            ResetSpawnSchedule();
        }

        private void Start()
        {
            if (spawnOnStart && spawningEnabled)
            {
                SpawnRandomCar();
            }

            timeSinceLastSpawn = 0f;
        }

        private void Update()
        {
            activeCars.RemoveWhere(car => car == null);

            if (!spawningEnabled)
            {
                return;
            }

            elapsedGameTime += Time.deltaTime;
            UpdateSpawnInterval();

            timeSinceLastSpawn += Time.deltaTime;
            if (timeSinceLastSpawn < currentSpawnInterval)
            {
                return;
            }

            SpawnRandomCar();
            timeSinceLastSpawn = 0f;
        }

        public bool IsTrackingCar(CarController car)
        {
            return car != null && activeCars.Contains(car);
        }

        public void NotifyCarExited(CarController car)
        {
            if (car == null || !activeCars.Remove(car))
            {
                return;
            }

            car.PrepareForExit();
            Destroy(car.gameObject);
        }

        public void StopSpawning()
        {
            spawningEnabled = false;
        }

        private void SpawnRandomCar()
        {
            if (!spawningEnabled
                || spawnPoint == null
                || carConveyor == null
                || carPrefabs == null
                || carPrefabs.Length == 0)
            {
                return;
            }

            int prefabIndex = Random.Range(0, carPrefabs.Length);
            CarController prefab = carPrefabs[prefabIndex];
            if (prefab == null)
            {
                return;
            }

            CarController spawnedCar = Instantiate(
                prefab,
                spawnPoint.position,
                spawnPoint.rotation);

            spawnedCar.SetAsActiveCar(carConveyor);
            activeCars.Add(spawnedCar);

            CarPlayerSortingController sortingController =
                spawnedCar.GetComponent<CarPlayerSortingController>();
            sortingController?.Initialize(playerRenderer);
        }

        private void UpdateSpawnInterval()
        {
            while (elapsedGameTime >= nextIntervalDecreaseTime)
            {
                currentSpawnInterval = Mathf.Max(
                    minimumSpawnInterval,
                    currentSpawnInterval - intervalDecreaseAmount);

                nextIntervalDecreaseTime += intervalDecreaseEverySeconds;
            }
        }

        private void ResetSpawnSchedule()
        {
            currentSpawnInterval = initialSpawnInterval;
            elapsedGameTime = 0f;
            nextIntervalDecreaseTime = intervalDecreaseEverySeconds;
            timeSinceLastSpawn = 0f;
            spawningEnabled = true;
        }

        private void OnValidate()
        {
            initialSpawnInterval = Mathf.Max(0.1f, initialSpawnInterval);
            intervalDecreaseEverySeconds = Mathf.Max(0.1f, intervalDecreaseEverySeconds);
            intervalDecreaseAmount = Mathf.Max(0f, intervalDecreaseAmount);
            minimumSpawnInterval = Mathf.Clamp(
                minimumSpawnInterval,
                0.1f,
                initialSpawnInterval);
        }
    }
}
