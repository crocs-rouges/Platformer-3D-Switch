using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System;

// Author : Romain Chevalier

namespace Com.IsartDigital.Manager
{
    public class SceneController : MonoBehaviour
    {
        #region Singleton
        private static SceneController instance;

        public static SceneController GetInstance()
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SceneController>();
                if (instance == null)
                {
                    GameObject lGameObject = new GameObject("SceneController");
                    instance = lGameObject.AddComponent<SceneController>();
                    DontDestroyOnLoad(lGameObject);
                }
            }
            return instance;
        }
        #endregion
        private const string GAME_SCENE_NAME = "Game Scene";
        private const string MAIN_MENU_NAME = "Main Menu";

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }
            instance = this;
        }

        /// <summary>
        /// Loads a scene Instantly by name
        /// </summary>
        /// <param name="pSceneName">Name of the scene to load</param>
        public void LoadScene(string pSceneName) => SceneManager.LoadScene(pSceneName);

        /// <summary>
        /// Loads a scene asynchronously useful for loading screens
        /// </summary>
        /// <param name="pSceneName">Name of the scene to load</param>
        /// <param name="pOnSceneLoaded">Callback executed when loading is done</param>
        public void LoadSceneAsync(string pSceneName, Action pOnSceneLoaded = null) =>
        StartCoroutine(LoadSceneCoroutine(pSceneName, pOnSceneLoaded));

        private IEnumerator LoadSceneCoroutine(string pSceneName, Action pOnSceneLoaded)
        {
            AsyncOperation lAsyncLoad = SceneManager.LoadSceneAsync(pSceneName);

            // Wait until the asynchronous scene fully loads
            while (!lAsyncLoad.isDone)
                yield return null;

            pOnSceneLoaded?.Invoke();
        }

        public void ReloadCurrentScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        public void LoadMainMenu(Action pOnSceneLoaded = null) => LoadSceneAsync(MAIN_MENU_NAME, pOnSceneLoaded);

        public void LoadGameScene(Action pOnSceneLoaded = null) => LoadSceneAsync(GAME_SCENE_NAME, pOnSceneLoaded);

        public bool IsSceneGameScene() => SceneManager.GetActiveScene().name == GAME_SCENE_NAME;
    }
}