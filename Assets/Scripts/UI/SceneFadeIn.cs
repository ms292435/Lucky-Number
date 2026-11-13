using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Arrivée dans le casino : l'écran part du noir et la salle apparaît en fondu (suite du fondu au noir de l'intro).
    /// Le Croupier attend la fin du fondu pour commencer ses explications. GameUI ajoute ce composant tout seul ;
    /// ajoute-le toi-même sur l'objet UI pour régler la durée.
    /// </summary>
    public class SceneFadeIn : MonoBehaviour
    {
        [Tooltip("Durée du fondu d'ouverture en arrivant dans le casino, en secondes.")]
        [SerializeField] float duration = 1.5f;

        /// <summary>True tant que l'écran n'est pas entièrement apparu.</summary>
        public static bool Active { get; private set; }

        IEnumerator Start()
        {
            if (duration <= 0f) yield break;
            Active = true;

            // Noir par-dessus tout, créé à la volée ; il bloque aussi les clics pendant le fondu.
            var canvasGo = new GameObject("Fondu d'ouverture", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var black = new GameObject("Noir", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            black.rectTransform.SetParent(canvasGo.transform, false);
            black.rectTransform.anchorMin = Vector2.zero;
            black.rectTransform.anchorMax = Vector2.one;
            black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
            black.color = Color.black;

            yield return null;   // une image noire le temps que la scène se mette en place
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            Destroy(canvasGo);
            Active = false;
        }

        void OnDestroy() => Active = false;
    }
}
