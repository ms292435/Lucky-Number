using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Victoire (777 atteint) : on laisse le joueur savourer quelques secondes, puis fondu au noir
    /// (image et son) et chargement de la scène de fin (EndingScreen : le casino au lever du jour, l'épilogue, THE END).
    /// GameUI ajoute ce composant tout seul s'il manque ; ajoute-le toi-même sur l'objet UI pour régler les délais.
    /// </summary>
    public class VictoryTransition : MonoBehaviour
    {
        [Tooltip("Secondes entre la victoire et le début du fondu (la pièce finit de tourner, le Croupier réagit).")]
        [SerializeField] float delay = 4f;
        [SerializeField] float fadeDuration = 1.5f;
        [Tooltip("Nom de la scène de fin (elle doit être dans la liste des scènes du build).")]
        [SerializeField] string endingScene = "Ending";

        GameManager game;
        bool running;

        void Start()
        {
            game = GameManager.Instance;
            if (game != null) game.GameWon += OnWon;
        }

        void OnDestroy()
        {
            if (game != null) game.GameWon -= OnWon;
        }

        void OnWon()
        {
            if (!running) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            running = true;
            yield return new WaitForSecondsRealtime(delay);

            // Écran noir par-dessus tout, créé à la volée (rien à préparer dans la scène).
            var canvasGo = new GameObject("Fondu de fin", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var black = new GameObject("Noir", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            black.rectTransform.SetParent(canvasGo.transform, false);
            black.rectTransform.anchorMin = Vector2.zero;
            black.rectTransform.anchorMax = Vector2.one;
            black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
            black.color = new Color(0f, 0f, 0f, 0f);   // bloque aussi les clics pendant le fondu

            float startVolume = AudioListener.volume;
            for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                float k = t / fadeDuration;
                black.color = new Color(0f, 0f, 0f, k);
                AudioListener.volume = startVolume * (1f - k);
                yield return null;
            }
            black.color = Color.black;
            AudioListener.volume = 0f;   // la scène de fin remet le son
            SceneManager.LoadScene(endingScene);
        }
    }
}
