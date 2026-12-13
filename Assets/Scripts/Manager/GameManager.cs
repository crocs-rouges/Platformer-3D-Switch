using UnityEngine;
using System;
using System.Linq;
using Com.IsartDigital.player;
using Com.IsartDigital.Utils;
using Com.IsartDigital.UI;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class GameManager : MonoBehaviour
    {
        public static Action<int, int> OnLetterChange { get; set; }
        public static Action<int, int> OnWheelChange { get; set; }
        public static Action OnWin { get; set; }

        private int finishLetterNumber;
        private int finishWheelNumber;

        private int currentLetterNumber;
        private int currentWheelNumber;

        private bool allLetterTake;
        private bool allWheelTake;


        protected virtual void Start()
        {
            // Find Number of Letter & Wheel
            WheelCollectible[] lWheels = FindObjectsByType<WheelCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            finishWheelNumber = lWheels.Count();
            if (finishWheelNumber == 0) allWheelTake = true;
            Debug.Log($"number of wheel to collect {finishWheelNumber}");

            LetterCollectible[] lLetters = FindObjectsByType<LetterCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            finishLetterNumber = lLetters.Count();
            if (finishLetterNumber == 0) allLetterTake = true;
            Debug.Log($"number of letter to collect {finishLetterNumber}");

            CustomTimer.CreateTimer(transform, 0.2f).OnTimeout += () =>
            {
                OnWheelChange?.Invoke(currentWheelNumber, finishWheelNumber);
                OnLetterChange?.Invoke(currentLetterNumber, finishLetterNumber);
            };

            Collectible.OnLetterCollect += AddLetterCollectible;
            Collectible.OnWheelCollect += AddWheelCollectible;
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
    }
}