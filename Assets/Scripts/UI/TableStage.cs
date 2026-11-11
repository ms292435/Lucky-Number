using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Bascule entre la scène normale (salle, lampe, Croupier, grande table) et le gros plan sur le tapis
    /// où se jouent les mini-jeux, les tickets et le pile ou face.
    /// Transition « zoom » : la scène normale grossit vers la table pendant que le gros plan apparaît en fondu,
    /// puis l'inverse au retour.
    /// </summary>
    public class TableStage : MonoBehaviour
    {
        [Tooltip("Contenu de la scène normale (son pivot est placé sur la table, centre du zoom).")]
        [SerializeField] RectTransform normalScene;
        [Tooltip("Gros plan sur la table (CanvasGroup, opaque une fois affiché).")]
        [SerializeField] CanvasGroup closeup;
        [SerializeField] float zoomDuration = 0.35f;
        [SerializeField] float zoomScale = 1.8f;

        /// <summary>Demandé par GameUI : true pendant les mini-jeux, tickets, pile ou face et victoire.</summary>
        public bool Open { get; set; }
        /// <summary>True quand le gros plan est entièrement affiché.</summary>
        public bool FullyOpen => progress >= 1f;
        /// <summary>True quand la scène normale est entièrement revenue (plus de zoom).</summary>
        public bool FullyClosed => progress <= 0f;

        float progress;

        void Start() => Apply();

        void Update()
        {
            float target = Open ? 1f : 0f;
            if (Mathf.Approximately(progress, target)) return;
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, zoomDuration));
            Apply();
        }

        void Apply()
        {
            float eased = progress * progress * (3f - 2f * progress);
            if (normalScene != null)
            {
                float s = Mathf.Lerp(1f, zoomScale, eased);
                normalScene.localScale = new Vector3(s, s, 1f);
            }
            if (closeup != null)
            {
                // Le gros plan n'apparaît qu'une fois le zoom bien entamé.
                closeup.alpha = Mathf.Clamp01((eased - 0.35f) / 0.65f);
                closeup.blocksRaycasts = progress >= 1f;
                closeup.interactable = progress >= 1f;
                bool visible = progress > 0f;
                if (closeup.gameObject.activeSelf != visible) closeup.gameObject.SetActive(visible);
            }
        }
    }
}
