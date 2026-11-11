using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Visuel du bonneteau sur le tapis : trois gobelets qui s'échangent (l'un passe devant, l'autre derrière),
    /// la bille montrée au début et révélée à la fin. On choisit en cliquant un gobelet ou avec le bandeau.
    /// Créé par le menu « Lucky Number > Reconstruire la scène (déjà fait) > 7. Gros plan sur la table ».
    /// </summary>
    public class ShellGameView : MonoBehaviour, IActionProvider
    {
        [SerializeField] ShellGameMiniGame miniGame;
        [SerializeField] GameObject content;
        [SerializeField] RectTransform cupArea;
        [SerializeField] Sprite cupSprite;
        [SerializeField] Sprite ballSprite;
        [SerializeField] Text hintText;
        [SerializeField] Text resultText;

        [Header("Disposition")]
        [SerializeField] Vector2 cupSize = new Vector2(52, 56);   // gobelet 26×28 agrandi ×2
        [SerializeField] Vector2 ballSize = new Vector2(16, 16);
        [SerializeField] float slotSpacing = 90f;
        [Tooltip("Hauteur dont le gobelet se soulève pour montrer la bille.")]
        [SerializeField] float liftReveal = 26f;
        [Tooltip("Décalage vertical pendant un échange (devant / derrière).")]
        [SerializeField] float swapDepth = 14f;

        readonly Image[] cups = new Image[3];
        Image ball;

        void OnDestroy()
        {
            if (miniGame != null) miniGame.SwapStarted -= OnSwap;
        }

        void OnSwap() => SoundManager.Play(Sfx.CupSwish);

        void Awake()
        {
            if (miniGame != null) miniGame.SwapStarted += OnSwap;
            if (cupArea == null) return;
            ball = CreateImage("Ball", ballSprite, ballSize, clickable: false);
            for (int i = 0; i < cups.Length; i++)
            {
                cups[i] = CreateImage($"Cup{i + 1}", cupSprite, cupSize, clickable: true);
                int cup = i;
                var button = cups[i].gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => { SoundManager.Play(Sfx.ButtonClick); miniGame?.Choose(cup); });
            }
        }

        void OnDisable() => SetVisible(false);
        void OnEnable() => SetVisible(miniGame != null && miniGame.IsRunning);

        void SetVisible(bool show)
        {
            if (content != null && content.activeSelf != show) content.SetActive(show);
        }

        void Update()
        {
            bool show = miniGame != null && miniGame.IsRunning;
            SetVisible(show);
            if (!show || ball == null) return;

            var phase = miniGame.CurrentPhase;
            bool reveal = phase == ShellGameMiniGame.Phase.Showing || phase == ShellGameMiniGame.Phase.Result;

            for (int cup = 0; cup < cups.Length; cup++)
            {
                float x = (miniGame.CupPosition(cup) - 1f) * slotSpacing;
                float lift = miniGame.CupLift(cup);
                // Pendant un échange, un gobelet passe derrière (plus haut, plus petit) et l'autre devant.
                float y = lift * swapDepth;
                float scale = 1f - 0.08f * lift;
                bool raised = reveal && (cup == miniGame.BallCup || (phase == ShellGameMiniGame.Phase.Result && cup == miniGame.ChosenCup));
                if (raised) y += liftReveal;

                var rt = cups[cup].rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
                rt.localScale = new Vector3(scale, scale, 1f);
                cups[cup].raycastTarget = phase == ShellGameMiniGame.Phase.Choosing;
            }
            // Le gobelet de devant est dessiné au-dessus des autres.
            SortCupsByDepth();

            ball.gameObject.SetActive(reveal);
            if (reveal)
            {
                float bx = (miniGame.CupPosition(miniGame.BallCup) - 1f) * slotSpacing;
                ball.rectTransform.anchoredPosition = new Vector2(Mathf.Round(bx), -cupSize.y / 2f + ballSize.y / 2f);
            }

            if (hintText != null)
                hintText.text = phase switch
                {
                    ShellGameMiniGame.Phase.Showing => "WATCH WHERE THE BALL IS...",
                    ShellGameMiniGame.Phase.Shuffling => "THE CROUPIER IS SHUFFLING.",
                    ShellGameMiniGame.Phase.Choosing => "CLICK THE CUP HIDING THE BALL.",
                    _ => ""
                };
            if (resultText != null)
                resultText.text = phase == ShellGameMiniGame.Phase.Result ? (miniGame.PlayerWon ? "YOU WIN!" : "YOU LOSE...") : "";
        }

        void SortCupsByDepth()
        {
            // La bille reste tout derrière ; les gobelets du plus « derrière » (lift > 0) au plus « devant ».
            ball.transform.SetSiblingIndex(0);
            var order = new List<int> { 0, 1, 2 };
            order.Sort((a, b) => miniGame.CupLift(b).CompareTo(miniGame.CupLift(a)));
            for (int i = 0; i < order.Count; i++) cups[order[i]].transform.SetSiblingIndex(i + 1);
        }

        Image CreateImage(string name, Sprite sprite, Vector2 size, bool clickable)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = cupArea.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(cupArea, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = clickable;
            return img;
        }

        // ---------- Bandeau d'actions ----------

        public MiniGameBase MiniGame => miniGame;

        /// <summary>On choisit en cliquant un gobelet ; seul Continue apparaît, à la fin.</summary>
        public void CollectActions(List<ActionSpec> actions)
        {
            if (miniGame == null || !miniGame.IsRunning) return;
            if (miniGame.CurrentPhase == ShellGameMiniGame.Phase.Result)
                actions.Add(new ActionSpec("CONTINUE", miniGame.Continue));
        }
    }
}
