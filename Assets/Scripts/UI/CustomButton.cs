using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using TMPro;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    public class CustomButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private Button thisBtn;
        private TextMeshProUGUI text;
        private Sequence mainSequence;

        [SerializeField] private bool hasBackground = false;
        [SerializeField] private Color backgroundColor = new Color();

        [Header("Text")]
        [SerializeField] private Color baseColor = Color.white;
        [SerializeField] private Color outlineColor = Color.black;
        [SerializeField, Range(0f, 1f)] private float outlineWidth = 0.2f;

        [Header("Animation")]
        [SerializeField] private float hoverZoom = 1.2f;
        [SerializeField] private bool randomRotation = false;
        [SerializeField] private float hoverRotationAngle = 5f;
        [SerializeField] private float hoverAnimationDuration = 0.2f;

        protected virtual void Start()
        {
            thisBtn = GetComponent<Button>();
            thisBtn.transition = Selectable.Transition.None;

            // Text
            text = GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.fontMaterial.DisableKeyword("OUTLINE_ON");
                text.color = baseColor;
            }

            // BackGround 
            Image lImage = GetComponentInChildren<Image>();
            if (hasBackground) lImage.color = backgroundColor;
            else lImage.color = new Color(lImage.color.r, lImage.color.g, lImage.color.b, 0);

            thisBtn.onClick.AddListener(OnClick);
            mainSequence = DOTween.Sequence();
        }
        #region Mouse Position
        public void OnPointerEnter(PointerEventData pEventData)
        {
            if (!thisBtn.interactable) return;
            OnHover();
        }

        public void OnPointerExit(PointerEventData pEventData)
        {
            if (!thisBtn.interactable) return;
            OnStopHover();
        }
        #endregion
        #region Selection
        public void OnSelect(BaseEventData pEventData)
        {
            if (!thisBtn.interactable) return;
            OnHover();
        }

        public void OnDeselect(BaseEventData pEventData) => OnStopHover();
        #endregion
        protected virtual void OnClick()
        {
            Debug.Log($"On Click");
            if (mainSequence != null && mainSequence.IsActive()) mainSequence.Kill();
        }

        #region Animation
        protected virtual void OnHover()
        {
            if (mainSequence != null && mainSequence.IsActive()) mainSequence.Kill();

            mainSequence = DOTween.Sequence().SetUpdate(true);
            mainSequence.Append(thisBtn.transform.DOScale(Vector3.one * hoverZoom, hoverAnimationDuration).SetEase(Ease.OutBack));

            float lRandomRotation = Random.Range(-1, 1);
            lRandomRotation = Mathf.Sign(lRandomRotation) * hoverRotationAngle;
            if (!randomRotation) lRandomRotation = hoverRotationAngle;

            mainSequence.Join(thisBtn.transform.DORotate(new Vector3(0, 0, lRandomRotation), hoverAnimationDuration).SetEase(Ease.OutBack));
            mainSequence.Play();

            if (text != null)
            {
                text.fontMaterial.EnableKeyword("OUTLINE_ON");
                text.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
                text.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            }

        }

        protected virtual void OnStopHover()
        {
            if (mainSequence != null && mainSequence.IsActive()) mainSequence.Kill();

            mainSequence = DOTween.Sequence();
            mainSequence.Append(thisBtn.transform.DOScale(Vector3.one * 1f, hoverAnimationDuration).SetEase(Ease.OutBack));
            mainSequence.Join(thisBtn.transform.DORotate(Vector3.zero, hoverAnimationDuration).SetEase(Ease.OutBack));
            mainSequence.Play();

            if (text != null) text.fontMaterial.DisableKeyword("OUTLINE_ON");
        }
        #endregion
    }
}
