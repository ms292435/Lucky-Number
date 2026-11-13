using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Visuel du blackjack : mains du Croupier et du joueur en sprites de cartes, boutons Hit / Stand.
    /// Animations : chaque carte glisse depuis le paquet (en haut à droite), une par une, dans l'ordre
    /// de distribution ; la carte cachée du Croupier se retourne quand le joueur reste.
    /// Le résultat n'apparaît qu'une fois toutes les animations terminées.
    /// </summary>
    public class BlackjackView : MonoBehaviour, IActionProvider
    {
        [SerializeField] BlackjackMiniGame miniGame;
        [SerializeField] GameObject content;

        [Header("Mains")]
        [SerializeField] RectTransform croupierRow;
        [SerializeField] RectTransform playerRow;
        [SerializeField] Vector2 cardSize = new Vector2(45, 64);
        [SerializeField] float cardGap = 4f;

        [Header("Animation")]
        [Tooltip("Temps entre deux cartes distribuées.")]
        [SerializeField] float dealInterval = 0.2f;
        [Tooltip("Durée du trajet d'une carte depuis le paquet.")]
        [SerializeField] float moveDuration = 0.25f;
        [Tooltip("Durée du retournement de la carte cachée.")]
        [SerializeField] float flipDuration = 0.25f;
        [Tooltip("Quand le joueur reste : temps entre deux cartes révélées par le Croupier.")]
        [SerializeField] float croupierRevealInterval = 0.5f;
        [Tooltip("Égalité : secondes pendant lesquelles on voit les deux mains et « TIE » avant la nouvelle main.")]
        [SerializeField] float tieDelay = 1.5f;
        [Tooltip("Position du paquet, depuis le coin haut-droit de la fenêtre.")]
        [SerializeField] Vector2 deckOffset = new Vector2(-34, -62);

        [Header("Textes et boutons")]
        [SerializeField] Text croupierTotal;
        [SerializeField] Text playerTotal;
        [SerializeField] Text resultText;
        [SerializeField] Button hitButton;
        [SerializeField] Button standButton;
        [SerializeField] Button continueButton;

        [Header("Sprites")]
        [Tooltip("52 cartes. Index = couleur × 13 + (valeur − 1). Couleurs : 0 pique, 1 cœur, 2 carreau, 3 trèfle. Valeurs : 1 = As … 13 = Roi.")]
        [SerializeField] Sprite[] cardSprites = new Sprite[52];
        [SerializeField] Sprite backSprite;

        /// <summary>Une carte affichée et l'état de son animation.</summary>
        class Slot
        {
            public Image image;
            public BlackjackMiniGame.Card card;
            public bool used;
            public float dealAt;            // instant où la carte quitte le paquet
            public bool faceDown;           // carte cachée du Croupier
            public float flipAt = -1f;      // instant du retournement (-1 = pas prévu)
            public bool dealSoundPlayed, flipSoundPlayed;
        }

        readonly List<Slot> croupierSlots = new List<Slot>();
        readonly List<Slot> playerSlots = new List<Slot>();
        Image deckImage;
        float nextDealTime;
        bool wasRunning;

        void Awake()
        {
            if (miniGame == null) return;
            if (hitButton != null) hitButton.onClick.AddListener(miniGame.Hit);
            if (standButton != null) standButton.onClick.AddListener(miniGame.Stand);
            if (continueButton != null) continueButton.onClick.AddListener(miniGame.Continue);
        }

        // La fenêtre se ferme souvent avant notre dernier Update : on masque tout de suite,
        // et on vérifie dès la réouverture, sinon l'ancien visuel reste affiché une frame.
        void OnDisable()
        {
            SetContentVisible(false);
            ResetHand(croupierSlots);
            ResetHand(playerSlots);
            wasRunning = false;
        }

        void OnEnable() => SetContentVisible(miniGame != null && miniGame.IsRunning);

        void SetContentVisible(bool show)
        {
            if (content != null && content.activeSelf != show) content.SetActive(show);
        }

        // ---------- Bandeau d'actions ----------

        bool lastAnimating;

        public MiniGameBase MiniGame => miniGame;

        /// <summary>Hit / Stand pendant la main (grisés pendant la distribution), Continue à la fin.</summary>
        public void CollectActions(List<ActionSpec> actions)
        {
            if (miniGame == null || !miniGame.IsRunning) return;
            if (miniGame.CurrentPhase == BlackjackMiniGame.Phase.PlayerTurn)
            {
                actions.Add(new ActionSpec("HIT", miniGame.Hit, !lastAnimating));
                actions.Add(new ActionSpec("STAND", miniGame.Stand, !lastAnimating));
            }
            else if (miniGame.CurrentPhase == BlackjackMiniGame.Phase.Result && !lastAnimating)
            {
                actions.Add(new ActionSpec("CONTINUE", miniGame.Continue));
            }
        }

        void Update()
        {
            bool show = miniGame != null && miniGame.IsRunning;
            SetContentVisible(show);
            if (!show)
            {
                wasRunning = false;
                return;
            }

            float now = Time.time;
            if (!wasRunning)
            {
                // Nouvelle partie : on repart de mains vides.
                ResetHand(croupierSlots);
                ResetHand(playerSlots);
                nextDealTime = now;
                wasRunning = true;
            }

            bool playing = miniGame.CurrentPhase == BlackjackMiniGame.Phase.PlayerTurn;
            EnsureDeck();
            SyncHands(now, playing);

            bool animating = false;
            animating |= DrawHand(croupierRow, croupierSlots, now);
            animating |= DrawHand(playerRow, playerSlots, now);

            lastAnimating = animating;
            UpdateTexts(playing, animating);

            // Égalité : une fois toutes les cartes retournées, on laisse voir le résultat, puis nouvelle main.
            bool tie = miniGame.CurrentPhase == BlackjackMiniGame.Phase.Tie;
            if (tie && !animating)
            {
                tieTimer += Time.deltaTime;
                if (tieTimer >= tieDelay) { tieTimer = 0f; miniGame.DealAgain(); }
            }
            else if (!tie) tieTimer = 0f;

            SetActive(hitButton, playing);
            SetActive(standButton, playing);
            SetActive(continueButton, miniGame.CurrentPhase == BlackjackMiniGame.Phase.Result && !animating);
            if (hitButton != null) hitButton.interactable = !animating;
            if (standButton != null) standButton.interactable = !animating;
        }

        // ---------- Suivi des mains ----------

        /// <summary>Repère les nouvelles cartes et planifie leur distribution, dans l'ordre joueur / Croupier.</summary>
        void SyncHands(float now, bool playing)
        {
            var player = miniGame.PlayerHand;
            var croupier = miniGame.CroupierHand;

            // Nouvelle main (égalité) : les cartes ont changé, on recommence la distribution.
            if (HandChanged(playerSlots, player) || HandChanged(croupierSlots, croupier))
            {
                ResetHand(playerSlots);
                ResetHand(croupierSlots);
                nextDealTime = Mathf.Max(nextDealTime, now) + 0.3f;
            }

            int max = Mathf.Max(player.Count, croupier.Count);
            for (int i = 0; i < max; i++)
            {
                if (i < player.Count) Assign(playerSlots, playerRow, i, player[i], now, faceDown: false);
                if (i < croupier.Count) Assign(croupierSlots, croupierRow, i, croupier[i], now, faceDown: playing && i == 1);
            }

            // Le joueur reste : la carte cachée se retourne avant que le Croupier tire.
            if (!playing && croupierSlots.Count > 1)
            {
                var hidden = croupierSlots[1];
                if (hidden.used && hidden.faceDown && hidden.flipAt < 0f)
                {
                    hidden.flipAt = Mathf.Max(now, hidden.dealAt + moveDuration);
                    // Le Croupier révèle ses cartes une par une : la carte cachée, puis chaque carte tirée,
                    // avec croupierRevealInterval secondes entre deux révélations (suspense).
                    for (int i = 2; i < croupierSlots.Count; i++)
                    {
                        float revealAt = hidden.flipAt + (i - 1) * croupierRevealInterval;
                        if (croupierSlots[i].used && croupierSlots[i].dealAt < revealAt)
                            croupierSlots[i].dealAt = revealAt;
                    }
                    nextDealTime = Mathf.Max(nextDealTime, hidden.flipAt + (croupierSlots.Count - 1) * croupierRevealInterval);
                }
            }
        }

        void Assign(List<Slot> slots, RectTransform row, int index, BlackjackMiniGame.Card card, float now, bool faceDown)
        {
            while (slots.Count <= index) slots.Add(new Slot { image = CreateCardImage(row, slots.Count) });
            var slot = slots[index];
            if (slot.used) return;

            slot.used = true;
            slot.card = card;
            slot.faceDown = faceDown;
            slot.flipAt = -1f;
            slot.dealSoundPlayed = slot.flipSoundPlayed = false;
            slot.dealAt = Mathf.Max(now, nextDealTime);
            nextDealTime = slot.dealAt + dealInterval;
        }

        static bool HandChanged(List<Slot> slots, List<BlackjackMiniGame.Card> hand)
        {
            int used = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].used) continue;
                used++;
                if (i >= hand.Count) return true;
                if (slots[i].card.Rank != hand[i].Rank || slots[i].card.Suit != hand[i].Suit) return true;
            }
            return used > hand.Count;
        }

        static void ResetHand(List<Slot> slots)
        {
            foreach (var s in slots)
            {
                s.used = false;
                s.flipAt = -1f;
                s.dealSoundPlayed = s.flipSoundPlayed = false;
                if (s.image != null) s.image.gameObject.SetActive(false);
            }
        }

        // ---------- Dessin ----------

        /// <summary>Place et anime les cartes d'une main. Renvoie true si une animation est en cours.</summary>
        bool DrawHand(RectTransform row, List<Slot> slots, float now)
        {
            if (row == null) return false;

            int n = 0;
            foreach (var s in slots) if (s.used) n++;

            // Les cartes se chevauchent si la main devient trop large pour la rangée.
            float step = cardSize.x + cardGap;
            if (n > 1) step = Mathf.Min(step, (row.rect.width - cardSize.x) / (n - 1));
            float x0 = -(cardSize.x + step * (n - 1)) / 2f;
            Vector2 deckLocal = DeckPositionIn(row);

            bool animating = false;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (!s.used) continue;

                var target = new Vector2(x0 + step * i, 0f);
                float t = (now - s.dealAt) / moveDuration;
                bool visible = t >= 0f;
                if (s.image.gameObject.activeSelf != visible) s.image.gameObject.SetActive(visible);
                if (!visible) { animating = true; continue; }
                if (!s.dealSoundPlayed) { s.dealSoundPlayed = true; SoundManager.Play(Sfx.CardDeal); }

                float eased = 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t));
                s.image.rectTransform.anchoredPosition = Vector2.Lerp(deckLocal, target, eased);
                if (t < 1f) animating = true;

                // Retournement : la carte s'aplatit, change de face, puis se redéploie.
                float scaleX = 1f;
                bool showBack = s.faceDown;
                if (s.faceDown && s.flipAt >= 0f)
                {
                    float p = (now - s.flipAt) / flipDuration;
                    if (p >= 1f) s.faceDown = showBack = false;
                    else if (p >= 0f)
                    {
                        animating = true;
                        showBack = p < 0.5f;
                        if (!showBack && !s.flipSoundPlayed) { s.flipSoundPlayed = true; SoundManager.Play(Sfx.CardFlip); }
                        scaleX = Mathf.Abs(1f - 2f * p);
                    }
                    else animating = true;
                }
                s.image.sprite = showBack ? backSprite : SpriteFor(s.card);
                s.image.rectTransform.localScale = new Vector3(scaleX, 1f, 1f);
            }
            return animating;
        }

        float tieTimer;
        readonly List<BlackjackMiniGame.Card> visibleCards = new List<BlackjackMiniGame.Card>();

        /// <summary>Cartes du Croupier arrivées sur le tapis et face visible (une carte compte dès la moitié de son retournement).</summary>
        List<BlackjackMiniGame.Card> VisibleCroupierCards(float now, out bool hiddenCard)
        {
            visibleCards.Clear();
            hiddenCard = false;
            foreach (var s in croupierSlots)
            {
                if (!s.used || now < s.dealAt + moveDuration) continue;
                bool faceUp = !s.faceDown || (s.flipAt >= 0f && now - s.flipAt >= flipDuration * 0.5f);
                if (faceUp) visibleCards.Add(s.card);
                else hiddenCard = true;
            }
            return visibleCards;
        }

        void UpdateTexts(bool playing, bool animating)
        {
            // Score du Croupier : seulement les cartes posées et retournées face visible, au fur et à mesure.
            if (croupierTotal != null)
            {
                var shown = VisibleCroupierCards(Time.time, out bool hiddenCard);
                string total = shown.Count == 0 ? "?" : BlackjackMiniGame.HandValue(shown).ToString();
                croupierTotal.text = hiddenCard && shown.Count > 0 ? $"CROUPIER: {total} + ?" : $"CROUPIER: {total}";
            }
            if (playerTotal != null)
                playerTotal.text = animating && playing ? "YOU: ..." : $"YOU: {miniGame.PlayerTotal}";

            if (resultText == null) return;
            if (miniGame.CurrentPhase == BlackjackMiniGame.Phase.Tie)
                resultText.text = animating ? "" : $"TIE! {miniGame.ResultText}".ToUpperInvariant();
            else if (playing) resultText.text = miniGame.Ties > 0 ? $"NEW HAND ({miniGame.Ties})" : "";
            else resultText.text = animating ? "" : $"{miniGame.ResultText} {(miniGame.PlayerWon ? "YOU WIN!" : "YOU LOSE...")}".ToUpperInvariant();
        }

        Image CreateCardImage(RectTransform row, int index)
        {
            var go = new GameObject($"Card{index}", typeof(RectTransform), typeof(Image));
            go.layer = row.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(row, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = cardSize;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        /// <summary>Petit paquet (dos de carte) d'où partent les cartes.</summary>
        void EnsureDeck()
        {
            if (deckImage != null || content == null || backSprite == null) return;
            var go = new GameObject("Deck", typeof(RectTransform), typeof(Image));
            go.layer = content.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(content.transform, false);
            rt.SetAsFirstSibling(); // derrière les cartes
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = deckOffset - new Vector2(cardSize.x / 2f, 0f);
            rt.sizeDelta = cardSize;
            deckImage = go.GetComponent<Image>();
            deckImage.sprite = backSprite;
            deckImage.raycastTarget = false;
        }

        /// <summary>Position du paquet exprimée dans le repère d'une rangée de cartes.</summary>
        Vector2 DeckPositionIn(RectTransform row)
        {
            if (deckImage == null) return new Vector2(row.rect.width / 2f, 0f);
            Vector3 world = deckImage.rectTransform.position;
            Vector3 local = row.InverseTransformPoint(world);
            // Les cartes ont leur pivot à gauche, le paquet aussi : on garde le même repère.
            return new Vector2(local.x, local.y);
        }

        Sprite SpriteFor(BlackjackMiniGame.Card card)
        {
            int index = card.Suit * 13 + (card.Rank - 1);
            return cardSprites != null && index >= 0 && index < cardSprites.Length ? cardSprites[index] : null;
        }

        static void SetActive(Component c, bool active)
        {
            if (c != null && c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }
    }
}
