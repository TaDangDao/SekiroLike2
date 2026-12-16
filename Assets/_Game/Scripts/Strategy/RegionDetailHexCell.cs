using UnityEngine;

namespace SekiroLike.Strategy
{
    // Marks an authored/detail hex so the selected world-map province can show the same shape in RTS view.
    public class RegionDetailHexCell : MonoBehaviour
    {
        public Vector2Int mapCoordinate;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }
    }
}
