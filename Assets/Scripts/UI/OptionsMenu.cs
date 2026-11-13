using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Menu des options : volume de la musique et des effets sonores, réglés au curseur et gardés d'une partie à l'autre.
    /// S'ouvre et se ferme avec Espace (sauf pendant un mini-jeu : Espace y arrête les rouleaux) ou Échap (partout).
    /// Le temps est en pause tant que le menu est ouvert.
    /// </summary>
    public class OptionsMenu : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Slider musicSlider;
        [SerializeField] Slider effectsSlider;
        [SerializeField] Button resumeButton;

        GameManager game;

        public bool IsOpen => panel != null && panel.activeSelf;

        void Start()
        {
            game = GameManager.Instance;
            if (panel != null) panel.SetActive(false);
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(VolumeSettings.Music);
                musicSlider.onValueChanged.AddListener(v => VolumeSettings.Music = v);
            }
            if (effectsSlider != null)
            {
                effectsSlider.SetValueWithoutNotify(VolumeSettings.Effects);
                effectsSlider.onValueChanged.AddListener(v => VolumeSettings.Effects = v);
            }
            if (resumeButton != null) resumeButton.onClick.AddListener(Close);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool escape = keyboard.escapeKey.wasPressedThisFrame;
            // Espace : pas pendant un mini-jeu (elle sert à arrêter les rouleaux de la machine à sous).
            bool space = keyboard.spaceKey.wasPressedThisFrame && (game == null || game.State != GameState.Interrupted || IsOpen);
            if (!escape && !space) return;

            // Évite qu'Espace « clique » aussi le dernier bouton sélectionné.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (panel == null) return;
            panel.SetActive(true);
            transform.SetAsLastSibling();   // par-dessus tout (écran de démarrage, fondus, gros plan…)
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(VolumeSettings.Music);
            if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(VolumeSettings.Effects);
            if (game != null) game.MenuOpen = true;
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
            if (game != null) game.MenuOpen = false;
        }

        void OnDisable()
        {
            if (game != null) game.MenuOpen = false;
        }
    }
}
