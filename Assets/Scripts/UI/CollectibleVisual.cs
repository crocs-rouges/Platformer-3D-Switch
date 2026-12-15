using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    public class CollectibleVisual : MonoBehaviour
    {
        public RenderTexture texture;
        [SerializeField] private Camera visualCamera;
        [SerializeField] private GameObject visualContainer;
        private Collectible collectibleVisual;
        private const int PIXEL_SIZE = 1080;


        public void Init(Collectible pItem)
        {
            SetNewVisual(pItem);
            // Texture
            texture = new RenderTexture(PIXEL_SIZE, PIXEL_SIZE, 16);
            visualCamera.targetTexture = texture;
        }

        public void SetNewVisual(Collectible pItem)
        {
            if (collectibleVisual != null) Destroy(collectibleVisual.gameObject);

            collectibleVisual = Instantiate(pItem, visualContainer.transform);
            foreach (Collider lCollider in collectibleVisual.GetComponentsInChildren<Collider>(true))
                Destroy(lCollider);
            collectibleVisual.transform.localPosition = Vector3.zero;
            collectibleVisual.transform.localScale = Vector3.one * 50f;
        }

        private void Update()
        {
            if (collectibleVisual == null) return;

            Vector3 lRotation = new Vector3(0, 20 * Time.deltaTime, 0);
            collectibleVisual.transform.Rotate(lRotation);
        }
    }
}