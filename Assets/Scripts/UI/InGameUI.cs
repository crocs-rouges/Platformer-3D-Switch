using UnityEngine;
using Com.IsartDigital.UI;
using UnityEngine.UI;
using TMPro;
using Com.IsartDigital.player;
using Com.IsartDigital.Input;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class InGameUI : MenuBase
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private TextMeshProUGUI speedText;
        [SerializeField] private Image valueSlider;

        [SerializeField] private TextMeshProUGUI letterCollectibleText;
        [SerializeField] private TextMeshProUGUI wheelCollectibleText;

        public override void Open()
        {
            base.Open();
            GameManager.OnLetterChange += AddLetterCollectible;
            GameManager.OnWheelChange += AddWheelCollectible;

            InputManager.OnPauseGame += Switch;
        }

        private void Update()
        {
            if (speedText != null)
                speedText.text = player.ActualMoveSpeed.ToString("F1");

            if (valueSlider != null)
            {
                float lValue = Mathf.InverseLerp(0, player.maxSpeed, player.ActualMoveSpeed);
                valueSlider.transform.localScale = new Vector3(lValue, 1f, 1f);
            }
        }

        private void AddLetterCollectible(int pCurrent, int pMax)
        {
            letterCollectibleText.text = $"{pCurrent}/{pMax}";
            Debug.Log($"change UI text");}
        private void AddWheelCollectible(int pCurrent, int pMax) => wheelCollectibleText.text = $"{pCurrent}/{pMax}";

    }
}