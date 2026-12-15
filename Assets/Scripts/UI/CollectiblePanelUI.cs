using UnityEngine;
using UnityEngine.UI;

// Author : Romain Chevalier

namespace Com.IsartDigital.UI
{
    public class CollectiblePanelUI : MonoBehaviour
    {
        [SerializeField] private CollectibleVisual visualPrefab;
        [SerializeField] private Collectible collectiblePrefab;
        [SerializeField] private RawImage visualImage;
        private CollectibleVisual visual;

        private void Start()
        {
            SpawnVisual(collectiblePrefab);
        }

        private void SpawnVisual(Collectible pItem)
        {
            if (visual != null) Destroy(visual.gameObject);
            visual = Instantiate(visualPrefab, transform);
            visual.transform.position = Vector3.one * 500f;

            visual.Init(pItem);
            visualImage.texture = visual.texture;
        }
    }
}