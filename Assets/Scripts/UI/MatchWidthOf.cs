using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Garde la même largeur et la même position horizontale qu'un autre objet du même parent
    /// (ex. la boîte de dialogue toujours aussi large que la scène principale, quelle que soit la taille de la fenêtre).
    /// Fonctionne aussi dans l'éditeur. La hauteur et la position verticale restent libres.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class MatchWidthOf : MonoBehaviour
    {
        [Tooltip("Objet dont on copie la largeur (même parent).")]
        public RectTransform target;

        void LateUpdate()
        {
            if (target == null) return;
            var rt = (RectTransform)transform;
            var min = new Vector2(target.anchorMin.x, rt.anchorMin.y);
            var max = new Vector2(target.anchorMax.x, rt.anchorMax.y);
            var offMin = new Vector2(target.offsetMin.x, rt.offsetMin.y);
            var offMax = new Vector2(target.offsetMax.x, rt.offsetMax.y);
            if (rt.anchorMin == min && rt.anchorMax == max && rt.offsetMin == offMin && rt.offsetMax == offMax) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
        }
    }
}
