using UnityEngine;
using UnityEngine.SceneManagement;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Scoring")]
        [SerializeField, Min(0)]
        private int scorePerInstalledPart = 100;

        [SerializeField, Min(0)]
        private int fullCompletionBonus = 300;

        [Header("Strikes")]
        [SerializeField, Min(1)]
        private int maxStrikes = 3;

        [Header("Scene References")]
        [SerializeField]
        private GameUI gameUI;

        [SerializeField]
        private CarSpawner carSpawner;

        [SerializeField]
        private PartSpawner[] partSpawners;

        [SerializeField]
        private ConveyorBelt[] conveyors;

        [SerializeField]
        private PlayerController playerController;

        [SerializeField]
        private PlayerCarryController playerCarryController;

        [SerializeField]
        private QTEController qteController;

        public int CurrentScore { get; private set; }
        public int CurrentStrikes { get; private set; }
        public int MaxStrikes => maxStrikes;
        public int ScorePerInstalledPart => scorePerInstalledPart;
        public int FullCompletionBonus => fullCompletionBonus;
        public bool IsGameOver { get; private set; }

        private void Awake()
        {
            CurrentScore = 0;
            CurrentStrikes = 0;
            IsGameOver = false;
            gameUI?.Initialize(this, CurrentScore, CurrentStrikes, maxStrikes);
        }

        public void RegisterCarExited(CarController car)
        {
            if (IsGameOver || car == null || !car.TryMarkEvaluated())
            {
                return;
            }

            AddScore(car.MissingPartsInstalledCount * scorePerInstalledPart);

            if (car.IsComplete)
            {
                AddScore(fullCompletionBonus);
            }
            else
            {
                AddStrike();
            }
        }

        public void AddScore(int amount)
        {
            if (IsGameOver || amount <= 0)
            {
                return;
            }

            CurrentScore += amount;
            gameUI?.UpdateScore(CurrentScore);
        }

        public void AddStrike()
        {
            if (IsGameOver)
            {
                return;
            }

            CurrentStrikes = Mathf.Min(CurrentStrikes + 1, maxStrikes);
            gameUI?.UpdateStrikes(CurrentStrikes, maxStrikes);

            if (CurrentStrikes >= maxStrikes)
            {
                TriggerGameOver();
            }
        }

        public void TriggerGameOver()
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            qteController?.CancelActiveQTE(false);
            carSpawner?.StopSpawning();

            if (partSpawners != null)
            {
                foreach (PartSpawner partSpawner in partSpawners)
                {
                    partSpawner?.StopSpawning();
                }
            }

            if (conveyors != null)
            {
                foreach (ConveyorBelt conveyor in conveyors)
                {
                    conveyor?.SetMovementEnabled(false);
                }
            }

            playerController?.SetInputEnabled(false);
            playerCarryController?.SetInputEnabled(false);
            gameUI?.ShowGameOver(CurrentScore);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        private void OnValidate()
        {
            scorePerInstalledPart = Mathf.Max(0, scorePerInstalledPart);
            fullCompletionBonus = Mathf.Max(0, fullCompletionBonus);
            maxStrikes = Mathf.Max(1, maxStrikes);
        }
    }
}
