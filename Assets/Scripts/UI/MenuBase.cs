using UnityEngine;
using UnityEngine.UI;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuBase : MonoBehaviour
    {
        protected CanvasGroup canvasGroup;
        protected Image backgroundImage;

        protected virtual void Start()
        {
            canvasGroup = GetComponent<CanvasGroup>();

            backgroundImage = GetComponent<Image>();
            if (backgroundImage != null) backgroundImage.raycastTarget = false;
        }
        public virtual void Open()
        {
            gameObject.SetActive(true);
            SetCanvasGroupState(true);
            if (backgroundImage != null) backgroundImage.raycastTarget = true;
        }

        public virtual void Close()
        {
            if (!gameObject.activeInHierarchy) return;
            SetCanvasGroupState(false);
            if (backgroundImage != null) backgroundImage.raycastTarget = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Updates visibility, raycast blocking, and interactability on the menu's CanvasGroup.
        /// </summary>
        protected void SetCanvasGroupState(bool pIsOpen)
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) return;
            canvasGroup.alpha = pIsOpen ? 1f : 0f;
            canvasGroup.blocksRaycasts = pIsOpen;
            canvasGroup.interactable = pIsOpen;
        }

        public virtual void Switch()
        {
            if (canvasGroup.alpha == 1f) Close();
            else Open();
        }
    }
}