using UnityEngine;
using UnityEngine.SceneManagement;

// Author : Romain Chevalier

namespace Com.IsartDigital.Utils
{
    public class BootstrapLoader : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            // is manager already here
            if (GameObject.Find("--- PERSISTENT ---") == null)
                // load manager scene on top of this one
                SceneManager.LoadScene("PersistentManagers", LoadSceneMode.Additive);
        }
    }
}