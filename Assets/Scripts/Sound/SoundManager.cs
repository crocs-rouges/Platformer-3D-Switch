using System.Linq;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class SoundManager : MonoBehaviour
    {
        #region Singleton
        private static SoundManager instance;
        public static SoundManager GetInstance()
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SoundManager>();
                if (instance == null)
                {
                    GameObject lGameObject = new GameObject(nameof(SoundManager));
                    instance = lGameObject.AddComponent<SoundManager>();
                    DontDestroyOnLoad(lGameObject);
                }
            }
            return instance;
        }
        #endregion
        [SerializeField] private AudioSource sfxAudioSourcePrefab;
        [SerializeField] private AudioSource musicAudioSourcePrefab;
        private AudioSource musicAudioSource;

        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                Debug.LogWarning(nameof(SoundManager) + " instance already exists, destroying the duplicate.");
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void PlaySoundFXClip(AudioClip pAudioClip, Vector3 pPosition = new Vector3(), float pVolume = 1f)
        {
            AudioSource lAudioSource = Instantiate(sfxAudioSourcePrefab, pPosition, Quaternion.identity);
            lAudioSource.clip = pAudioClip;
            PlaySound(lAudioSource, pVolume);
        }

        public void PlayRandomSoundFXClip(AudioClip[] pAudioClip, Vector3 pPosition = new Vector3(), float pVolume = 1f)
        {
            if (pAudioClip.Count() == 0) return;
            int lRandomIndex = Random.Range(0, pAudioClip.Length);
            AudioSource lAudioSource = Instantiate(sfxAudioSourcePrefab, pPosition, Quaternion.identity);
            lAudioSource.clip = pAudioClip[lRandomIndex];
            PlaySound(lAudioSource, pVolume);
        }

        private void PlaySound(AudioSource pAudioSource, float pVolume = 1f)
        {
            pAudioSource.volume = pVolume;
            pAudioSource.pitch = Random.Range(0.85f, 1.15f);
            pAudioSource.Play();
            float lClipLength = pAudioSource.clip.length;
            Destroy(pAudioSource.gameObject, lClipLength);
        }

        public void PlayMusic(AudioClip pAudioClip, Vector3 pPosition = new Vector3(), float pVolume = 1f)
        {
            if (musicAudioSource != null)
            {
                musicAudioSource.Stop();
                Destroy(musicAudioSource.gameObject);
            }

            musicAudioSource = Instantiate(sfxAudioSourcePrefab, pPosition, Quaternion.identity);
            musicAudioSource.clip = pAudioClip;
            musicAudioSource.volume = pVolume;
            musicAudioSource.Play();
        }

        protected virtual void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}