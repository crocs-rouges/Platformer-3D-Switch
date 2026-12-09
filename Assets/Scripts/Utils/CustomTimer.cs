using System;
using UnityEngine;

namespace Com.IsartDigital.Utils
{
    public class CustomTimer : MonoBehaviour
    {
        [Header("Parameter")]
        public float waitTime = 2.0f;
        public bool autoStart = true;
        public bool loop = false;
        public bool useFixedUpdate = false;

        [Header("Events")]
        public Action OnTimeout { get; set; }
        public Action<float> OnUpdate { get; set; } // Progression 0 to 1

        private float currentTime = 0f;
        private bool isRunning = false;

        /// <summary>
        /// Static factory method to create a single-use timer without parent
        /// </summary>
        public static CustomTimer CreateTimer(float pWaitTime = 1f)
            => CreateTimer(null, pWaitTime);

        /// <summary>
        /// Static factory method to create a single-use timer as a child
        /// </summary>
        /// <param name="pParent">parent transform of the Timer</param>
        /// <param name="pWaitTime">Time for the Timer to Wait before Launching OnTimeOut</param>
        /// <returns></returns>
        public static CustomTimer CreateTimer(Transform pParent, float pWaitTime = 1f)
        {
            // Create a temporary GameObject
            GameObject lTimerGo = new GameObject("RuntimeTimer");

            if (pParent != null)
            {
                lTimerGo.transform.SetParent(pParent);
                lTimerGo.transform.localPosition = Vector3.zero;
            }

            // Add the Timer component
            CustomTimer lTimer = lTimerGo.AddComponent<CustomTimer>();
            lTimer.waitTime = pWaitTime;
            return lTimer;
        }

        /// <summary>
        /// Static factory method to create a looping timer without parent
        /// </summary>
        public static CustomTimer CreateTimerLoop(float pWaitTime = 1f)
            => CreateTimerLoop(null, pWaitTime);

        /// <summary>
        /// Static factory method to create a looping timer as a child
        /// </summary>
        /// <param name="pParent"></param>
        /// <param name="pWaitTime"></param>
        /// <returns></returns>
        public static CustomTimer CreateTimerLoop(Transform pParent, float pWaitTime = 1f)
        {
            CustomTimer lTimer = CreateTimer(pParent, pWaitTime);
            lTimer.loop = true;
            return lTimer;
        }

        private void Start()
        {
            if (autoStart) StartTimer();
        }

        private void Update()
        {
            if (useFixedUpdate) return;
            ProcessTimer(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (useFixedUpdate) ProcessTimer(Time.fixedDeltaTime);
        }

        private void ProcessTimer(float pDeltaTime)
        {
            if (!isRunning) return;
            currentTime += pDeltaTime;

            if (OnUpdate != null && waitTime > 0f)
                OnUpdate.Invoke(Mathf.Clamp01(currentTime / waitTime));

            if (currentTime < waitTime) return;

            if (OnTimeout != null) OnTimeout.Invoke();
            if (loop) currentTime = 0f; // Reset for loop
            else StopTimer(); // Stop Timer
        }

        public void StartTimer()
        {
            currentTime = 0f;
            isRunning = true;
        }

        public void StopTimer()
        {
            isRunning = false;
            Destroy(gameObject);
        }
    }
}