using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Boîte de dialogue en bas de l'écran : les répliques du Croupier s'y écrivent lettre par lettre.
    /// La dernière réplique reste affichée (atténuée) jusqu'à la suivante.
    /// Texte en majuscules : la police pixel n'a pas de minuscules. Clic sur la boîte = afficher la réplique entière,
    /// puis (réplique entière) AdvanceRequested, pour passer à la suivante pendant l'explication des règles.
    /// La taille et la place du texte (« Line ») sont celles réglées dans l'éditeur : rien n'est modifié au lancement.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        [SerializeField] Text lineText;
        [SerializeField] float charactersPerSecond = 45f;
        [SerializeField] Color activeColor = new Color32(236, 228, 207, 255);
        [Tooltip("Couleur de la réplique une fois son temps d'affichage passé.")]
        [SerializeField] Color idleColor = new Color32(150, 140, 120, 255);

        /// <summary>Clic sur la boîte alors que la réplique est entièrement écrite.</summary>
        public event System.Action AdvanceRequested;
        public bool LineComplete => shown >= fullLine.Length;

        CroupierDialogue dialogue;
        string fullLine = "";
        float shown;

        void Start()
        {
            if (GameManager.Instance != null)
                dialogue = GameManager.Instance.GetComponentInChildren<CroupierDialogue>();
            if (dialogue != null) dialogue.LineChanged += OnLine;
            if (lineText != null) lineText.text = "";
            // Le message de bienvenue a pu partir avant notre abonnement : on le reprend.
            if (dialogue != null && !string.IsNullOrEmpty(dialogue.CurrentLine)) OnLine(dialogue.CurrentEvent, dialogue.CurrentLine);

            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() =>
            {
                if (!LineComplete) shown = fullLine.Length;
                else AdvanceRequested?.Invoke();
            });
        }

        void OnDestroy()
        {
            if (dialogue != null) dialogue.LineChanged -= OnLine;
        }

        void OnLine(CroupierEvent evt, string line)
        {
            // Points de suspension en trois points : la police n'a pas le caractère « … ».
            fullLine = (line ?? "").Replace("…", "...").ToUpperInvariant();
            shown = 0f;
        }

        void Update()
        {
            if (lineText == null) return;
            if (shown < fullLine.Length) shown += charactersPerSecond * Time.unscaledDeltaTime;
            int count = Mathf.Min(fullLine.Length, Mathf.FloorToInt(shown));
            if (lineText.text.Length != count) lineText.text = fullLine.Substring(0, count);
            lineText.color = dialogue != null && dialogue.IsShowing ? activeColor : idleColor;
        }
    }
}
