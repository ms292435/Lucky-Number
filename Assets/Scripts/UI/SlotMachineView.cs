using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Visuel de la machine à sous : trois rouleaux de sprites qui défilent vers le bas,
    /// masqués par une fenêtre (RectMask2D). Le symbole au centre est celui qui compte.
    /// </summary>
    public class SlotMachineView : MonoBehaviour, IActionProvider
    {
        const int VisibleCells = 4; // symbole au-dessus, centre, deux en dessous pour le défilement

        [SerializeField] SlotMachineMiniGame miniGame;
        [SerializeField] GameObject content;

        [Header("Rouleaux")]
        [Tooltip("Les fenêtres des rouleaux (avec RectMask2D), de gauche à droite.")]
        [SerializeField] RectTransform[] reels = new RectTransform[3];
        [Tooltip("Taille d'affichage d'un symbole. 48 = sprite 16×16 agrandi ×3.")]
        [SerializeField] float cellSize = 48f;
        [Tooltip("Sprites dans le même ordre que les symboles du mini-jeu (le premier est le 7).")]
        [SerializeField] Sprite[] symbolSprites = new Sprite[5];

        [Header("Textes et boutons")]
        [SerializeField] Text hintText;
        [SerializeField] Text resultText;
        [SerializeField] Button stopButton;
        [SerializeField] Text stopLabel;
        [SerializeField] Button continueButton;

        Image[,] cells;

        void Awake()
        {
            if (miniGame == null) return;
            if (stopButton != null)
            {
                // Arrêt dès l'appui (et non au relâchement du clic) : c'est un jeu de timing.
                var trigger = stopButton.gameObject.AddComponent<EventTrigger>();
                var press = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                press.callback.AddListener(_ => { if (stopButton.interactable) miniGame.StopReel(); });
                trigger.triggers.Add(press);
            }
            if (continueButton != null) continueButton.onClick.AddListener(miniGame.Continue);
            BuildCells();
            MakeReelsClickable();
        }

        /// <summary>Clic sur un rouleau = l'arrêter (dès l'appui : c'est un jeu de timing).</summary>
        void MakeReelsClickable()
        {
            for (int r = 0; r < reels.Length; r++)
            {
                if (reels[r] == null) continue;
                var image = reels[r].GetComponent<Image>();
                if (image != null) image.raycastTarget = true;
                var trigger = reels[r].gameObject.GetComponent<EventTrigger>() ?? reels[r].gameObject.AddComponent<EventTrigger>();
                var press = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                int reel = r;
                press.callback.AddListener(_ =>
                {
                    if (miniGame.CurrentPhase != SlotMachineMiniGame.Phase.Spinning || miniGame.IsStopped(reel)) return;
                    SoundManager.Play(Sfx.ButtonClick);
                    miniGame.StopReel(reel);
                });
                trigger.triggers.Add(press);
            }
        }

        void BuildCells()
        {
            cells = new Image[reels.Length, VisibleCells];
            for (int r = 0; r < reels.Length; r++)
            {
                if (reels[r] == null) continue;
                for (int k = 0; k < VisibleCells; k++)
                {
                    var go = new GameObject($"Symbol{k}", typeof(RectTransform), typeof(Image));
                    go.layer = reels[r].gameObject.layer;
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(reels[r], false);
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cellSize, cellSize);
                    var img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    cells[r, k] = img;
                }
            }
        }

        // La fenêtre se ferme souvent avant notre dernier Update : on masque tout de suite,
        // et on vérifie dès la réouverture, sinon l'ancien visuel reste affiché une frame.
        void OnDisable()
        {
            SetContentVisible(false);
            SoundManager.SetLoop(Sfx.SlotSpin, false);
        }

        int lastNextReel = -1;
        bool wasSpinning;

        /// <summary>Rouleaux qui tournent : son en boucle ; chaque arrêt : « clonk ».</summary>
        void UpdateSounds(bool show)
        {
            bool spinning = show && miniGame.CurrentPhase == SlotMachineMiniGame.Phase.Spinning;
            SoundManager.SetLoop(Sfx.SlotSpin, spinning);
            int next = show ? miniGame.NextReel : -1;
            if (show && lastNextReel >= 0 && next > lastNextReel) SoundManager.Play(Sfx.ReelStop);
            lastNextReel = next;
            // Victoire : le son part dès que le dernier rouleau s'arrête sur la combinaison gagnante.
            bool result = show && miniGame.CurrentPhase == SlotMachineMiniGame.Phase.Result;
            if (wasSpinning && result && miniGame.PlayerWon) SoundManager.Play(Sfx.SlotWin);
            wasSpinning = spinning;
        }
        void OnEnable()
        {
            SetContentVisible(miniGame != null && miniGame.IsRunning);
            if (miniGame != null && miniGame.IsRunning && cells != null) DrawReels();
        }

        void SetContentVisible(bool show)
        {
            if (content != null && content.activeSelf != show) content.SetActive(show);
        }

        void Update()
        {
            bool show = miniGame != null && miniGame.IsRunning;
            UpdateSounds(show);
            SetContentVisible(show);
            if (!show || cells == null) return;

            // Touche Espace : même effet que le bouton Stop.
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && miniGame.CurrentPhase == SlotMachineMiniGame.Phase.Spinning)
                miniGame.StopReel();

            DrawReels();
        }

        /// <summary>Place les symboles des rouleaux et met à jour textes et boutons.</summary>
        void DrawReels()
        {
            int count = miniGame.SymbolCount;
            for (int r = 0; r < reels.Length; r++)
            {
                if (reels[r] == null) continue;
                float pos = miniGame.ReelPosition(r);
                int baseIndex = Mathf.FloorToInt(pos);
                float frac = pos - baseIndex;

                // La cellule k affiche le symbole (base + k - 1) et descend quand la position avance.
                for (int k = 0; k < VisibleCells; k++)
                {
                    int offset = k - 1;
                    int index = ((baseIndex + offset) % count + count) % count;
                    var img = cells[r, k];
                    img.sprite = index < symbolSprites.Length ? symbolSprites[index] : null;
                    img.enabled = img.sprite != null;
                    img.rectTransform.anchoredPosition = new Vector2(0f, (offset - frac) * cellSize);
                }
            }

            bool spinning = miniGame.CurrentPhase == SlotMachineMiniGame.Phase.Spinning;
            if (hintText != null) hintText.text = $"CLICK A REEL TO STOP IT (OR SPACE). {miniGame.SevensToWin} SEVENS TO WIN.";
            if (stopLabel != null) stopLabel.text = $"STOP REEL {Mathf.Min(miniGame.NextReel + 1, reels.Length)}";
            if (resultText != null)
                resultText.text = spinning ? "" : $"{miniGame.SevenCount} SEVEN(S): {(miniGame.PlayerWon ? "YOU WIN!" : "YOU LOSE...")}";

            SetActive(stopButton, spinning);
            SetActive(continueButton, !spinning);
        }

        static void SetActive(Component c, bool active)
        {
            if (c != null && c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }

        // ---------- Bandeau d'actions ----------

        public MiniGameBase MiniGame => miniGame;

        /// <summary>On arrête les rouleaux en cliquant dessus (ou Espace) ; seul Continue apparaît, à la fin.</summary>
        public void CollectActions(List<ActionSpec> actions)
        {
            if (miniGame == null || !miniGame.IsRunning) return;
            if (miniGame.CurrentPhase == SlotMachineMiniGame.Phase.Result)
                actions.Add(new ActionSpec("CONTINUE", miniGame.Continue));
        }
    }
}
