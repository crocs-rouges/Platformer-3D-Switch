using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.Utils
{
    public class MakePersistent : MonoBehaviour
    {
        private static MakePersistent instance;

        private void Awake()
        {
            // To Ensure we don't have Multiple Instance if we Reload Main Scene
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
