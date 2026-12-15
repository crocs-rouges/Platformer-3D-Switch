using UnityEngine;
using System;
using Com.IsartDigital.player;
using Com.IsartDigital.Utils;
using System.Linq;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class GameManager : MonoBehaviour
    {
        #region Singleton
        private static GameManager instance;

        public static GameManager GetInstance()
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<GameManager>();
                if (instance == null)
                {
                    GameObject lGameObject = new GameObject(nameof(GameManager));
                    instance = lGameObject.AddComponent<GameManager>();
                    DontDestroyOnLoad(lGameObject);
                }
            }
            return instance;
        }
        #endregion

        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                Debug.LogWarning(nameof(GameManager) + " instance already exists, destroying the duplicate.");
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            Collectible.OnLetterCollect += AddLetterCollectible;
            Collectible.OnWheelCollect += AddWheelCollectible;
            CheckPoint.OnCheckPointChange += UpdateCheckPointPosition;
        }

        public static Action<int, int> OnLetterChange { get; set; }
        public static Action<int, int> OnWheelChange { get; set; }
        public static Action OnWin { get; set; }

        private int finishLetterNumber;
        private int finishWheelNumber;

        private int currentLetterNumber;
        private int currentWheelNumber;

        private bool allLetterTake;
        private bool allWheelTake;


        public Vector3 lastCheckPointPosition;


        protected virtual void Start()
        {
            // Find Number of Letter & Wheel
            WheelCollectible[] lWheels = FindObjectsByType<WheelCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            finishWheelNumber = lWheels.Count() - 1;
            if (finishWheelNumber == 0) allWheelTake = true;
            Debug.Log($"number of wheel to collect {finishWheelNumber}");

            LetterCollectible[] lLetters = FindObjectsByType<LetterCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            finishLetterNumber = lLetters.Count() - 1;
            if (finishLetterNumber == 0) allLetterTake = true;
            Debug.Log($"number of letter to collect {finishLetterNumber}");

            CustomTimer.CreateTimer(transform, 1f).OnTimeout += () =>
            {
                OnWheelChange?.Invoke(currentWheelNumber, finishWheelNumber);
                OnLetterChange?.Invoke(currentLetterNumber, finishLetterNumber);
            };
        }

        private void AddLetterCollectible()
        {
            currentLetterNumber++;
            if (currentLetterNumber >= finishLetterNumber)
            {
                allLetterTake = true;
                CheckWin();
            }
            OnLetterChange?.Invoke(currentLetterNumber, finishLetterNumber);
        }

        private void AddWheelCollectible()
        {
            currentWheelNumber++;
            if (currentWheelNumber >= finishWheelNumber)
            {
                allWheelTake = true;
                CheckWin();
            }
            OnWheelChange?.Invoke(currentWheelNumber, finishWheelNumber);
        }

        private void CheckWin()
        {
            if (!allLetterTake || !allWheelTake) return;

            // Show Win Screen
            PlayerController.OnKillPlayer?.Invoke();
            OnWin?.Invoke();
        }

        private void UpdateCheckPointPosition(Vector3 pNewPos)
        {
            if (pNewPos == lastCheckPointPosition) return;
            Debug.Log($"new checkPoint Pos");
            lastCheckPointPosition = pNewPos;
        }

        protected virtual void OnDestroy()
        {
            if (instance == this)
            {
                Collectible.OnLetterCollect -= AddLetterCollectible;
                Collectible.OnWheelCollect -= AddWheelCollectible;
                CheckPoint.OnCheckPointChange -= UpdateCheckPointPosition;
                instance = null;
            }
        }
    }
}