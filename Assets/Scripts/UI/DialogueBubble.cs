using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>Bulle de dialogue du Croupier : visible tant qu'une réplique est affichée.</summary>
    public class DialogueBubble : MonoBehaviour
    {
        [SerializeField] GameObject bubble;
        [SerializeField] Text lineText;

        CroupierDialogue dialogue;

        void Start()
        {
            if (GameManager.Instance != null)
                dialogue = GameManager.Instance.GetComponentInChildren<CroupierDialogue>();
        }

        void Update()
        {
            bool show = dialogue != null && dialogue.IsShowing;
            if (bubble != null && bubble.activeSelf != show) bubble.SetActive(show);
            if (show && lineText != null) lineText.text = dialogue.CurrentLine;
        }
    }
}
