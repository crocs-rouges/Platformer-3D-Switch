using UnityEngine;
using UnityEngine.UI;
using Com.IsartDigital.Manager;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    public class WinMenu : MenuBase
    {
        [SerializeField] private Button keepPlayingBtn;
        [SerializeField] private Button restartBtn;

        protected override void Start()
        {
            base.Start();
            restartBtn.onClick.AddListener(SceneController.GetInstance().ReloadCurrentScene);
            keepPlayingBtn.onClick.AddListener(KeepPlaying);

            GameManager.OnWin += Open;
            Close();
        }

        private void KeepPlaying()
        {
            Close();
            PlayerController.OnRespawnPlayer?.Invoke();
        }

        public override void Open()
        {
            base.Open();
            keepPlayingBtn.Select();
        }
    }
}