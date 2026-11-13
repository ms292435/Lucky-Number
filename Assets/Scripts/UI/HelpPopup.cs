using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Petit bouton « ? » qui ouvre une fenêtre d'aide (ex. les règles du blackjack). Un clic sur la fenêtre la ferme.
    /// La fenêtre se referme aussi toute seule quand le mini-jeu disparaît.
    /// </summary>
    public class HelpPopup : MonoBehaviour
    {
        [SerializeField] Button openButton;
        [SerializeField] GameObject panel;
        [Tooltip("Zone cliquable qui ferme la fenêtre (en général la fenêtre elle-même ou le fond assombri).")]
        [SerializeField] Button closeButton;

        void Start()
        {
            if (panel != null) panel.SetActive(false);
            if (openButton != null) openButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        void OnDisable() => Close();

        void Toggle()
        {
            if (panel != null) panel.SetActive(!panel.activeSelf);
        }

        void Close()
        {
            if (panel != null) panel.SetActive(false);
        }
    }
}
