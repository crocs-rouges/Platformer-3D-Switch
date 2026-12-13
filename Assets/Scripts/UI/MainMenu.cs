using System;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using Unity.Cinemachine;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    public class MainMenu : MenuBase
    {
        [SerializeField] private InGameUI inGameUI;
        [SerializeField] private TextMeshProUGUI pressAnyKeyText;
        [SerializeField] private CinemachineCamera tittleScreenCamera;
        [SerializeField] private CinemachineCamera playerCamera;

        private IDisposable anyButtonListener;

        protected override void Start()
        {
            base.Start();
            if (isActiveAndEnabled) SubscribeAnyButton();
            PlayerController.OnKillPlayer?.Invoke();
            inGameUI.Close();
            Open();
        }

        public override void Open()
        {
            base.Open();
            SubscribeAnyButton();
            tittleScreenCamera.gameObject.SetActive(true);
            playerCamera.gameObject.SetActive(false);
        }

        public override void Close()
        {
            UnsubscribeAnyButton();
            base.Close();
            inGameUI.Open();
        }

        private void OnAnyButtonPressed(InputControl pInput)
        {
            if (this == null || !isActiveAndEnabled)
            {
                UnsubscribeAnyButton();
                return;
            }
            if (canvasGroup.alpha == 0f) return;

            Debug.Log($"close Main Menu");
            Close();
            PlayerController.OnRespawnPlayer?.Invoke();
            tittleScreenCamera.gameObject.SetActive(false);
            playerCamera.gameObject.SetActive(true);
        }

        private void SubscribeAnyButton()
        {
            UnsubscribeAnyButton();
            anyButtonListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPressed);
        }

        private void UnsubscribeAnyButton()
        {
            anyButtonListener?.Dispose();
            anyButtonListener = null;
        }

        private void OnDisable() => UnsubscribeAnyButton();
        private void OnDestroy() => UnsubscribeAnyButton();
    }
}