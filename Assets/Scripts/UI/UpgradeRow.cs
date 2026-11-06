using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Une ligne du panneau des améliorations. Se met à jour toute seule à partir du GameManager.
    /// Le visuel (fond, icône, bouton) se change librement : seules les références comptent.
    /// Options : niveau en petites lumières, sprite « MAX » au maximum, prix qui pulse quand on peut acheter,
    /// ligne qui rebondit à l'achat.
    /// </summary>
    public class UpgradeRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public UpgradeType type;

        [Header("Références (optionnelles sauf le bouton)")]
        public Image icon;
        public Text nameText;
        public Text levelText;
        public Text effectText;
        public Button buyButton;
        public Text priceText;

        [Header("Niveau en lumières (optionnel)")]
        public RectTransform pipContainer;
        public Sprite pipOn;
        public Sprite pipOff;
        public float pipSpacing = 7f;

        [Header("Bouton du prix")]
        [Tooltip("Sprite du bouton quand l'amélioration est au maximum.")]
        public Sprite maxedSprite;
        public Color affordablePriceColor = new Color32(20, 10, 6, 255);
        public Color unaffordablePriceColor = new Color32(140, 126, 106, 255);
        public Color maxedPriceColor = new Color32(245, 214, 107, 255);

        [Header("Texte")]
        [Tooltip("Met les noms en majuscules (police sans minuscules).")]
        public bool uppercaseNames = true;

        [Header("Animations")]
        public bool pulseWhenAffordable = true;
        [Range(0f, 0.2f)] public float pulseAmount = 0.04f;
        public bool popOnPurchase = true;

        GameManager game;
        readonly List<Image> pips = new List<Image>();
        bool maxedApplied;
        Coroutine pop;

        void Start()
        {
            game = GameManager.Instance;
            if (game == null) return;
            if (buyButton != null) buyButton.onClick.AddListener(() => game.TryBuyUpgrade(type));
            game.UpgradeBought += OnUpgradeBought;
            BuildPips();
        }

        void OnDestroy()
        {
            if (game != null) game.UpgradeBought -= OnUpgradeBought;
        }

        // Survol : la bulle d'explication (UpgradeTooltip) s'affiche à côté de la ligne.
        public void OnPointerEnter(PointerEventData eventData) => UpgradeTooltip.Current?.Show(this);
        public void OnPointerExit(PointerEventData eventData) => UpgradeTooltip.Current?.Hide(this);
        void OnDisable() => UpgradeTooltip.Current?.Hide(this);

        void BuildPips()
        {
            if (pipContainer == null || pipOn == null) return;
            var def = game.Upgrades?.Get(type);
            if (def == null) return;
            for (int i = 0; i < def.MaxLevel; i++)
            {
                var go = new GameObject($"Pip{i + 1}", typeof(RectTransform), typeof(Image));
                go.layer = pipContainer.gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(pipContainer, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(i * pipSpacing, 0f);
                rt.sizeDelta = new Vector2(pipOn.rect.width, pipOn.rect.height);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                pips.Add(img);
            }
        }

        void Update()
        {
            if (game == null || game.Upgrades == null) return;
            var def = game.Upgrades.Get(type);
            if (def == null) return;

            int level = game.Upgrades.Level(type);
            bool maxed = game.Upgrades.IsMaxed(type);
            bool canBuy = game.CanBuyUpgrade(type);

            if (nameText != null) nameText.text = uppercaseNames ? def.displayName.ToUpperInvariant() : def.displayName;
            if (levelText != null) levelText.text = maxed ? "MAX" : $"Lv {level}/{def.MaxLevel}";
            // Effet actuel > effet au prochain niveau, avec l'unité.
            if (effectText != null) effectText.text = UpgradeFormat.EffectLine(game, type);
            if (priceText != null)
            {
                priceText.text = maxed ? "MAX" : game.Upgrades.NextPrice(type).ToString();
                priceText.color = maxed ? maxedPriceColor : canBuy ? affordablePriceColor : unaffordablePriceColor;
            }
            for (int i = 0; i < pips.Count; i++) pips[i].sprite = i < level ? pipOn : pipOff;

            if (buyButton != null)
            {
                buyButton.interactable = canBuy;
                if (maxed && !maxedApplied) ApplyMaxedLook();

                float scale = 1f;
                if (pulseWhenAffordable && canBuy) scale += pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
                buyButton.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        /// <summary>Au maximum : sprite « MAX » fixe (au lieu du sprite « indisponible »).</summary>
        void ApplyMaxedLook()
        {
            maxedApplied = true;
            if (maxedSprite == null) return;
            buyButton.transition = Selectable.Transition.None;
            buyButton.image.sprite = maxedSprite;
        }

        void OnUpgradeBought(UpgradeType bought, int level)
        {
            if (bought != type || !popOnPurchase || !isActiveAndEnabled) return;
            if (pop != null) StopCoroutine(pop);
            pop = StartCoroutine(Pop());
        }

        IEnumerator Pop()
        {
            const float duration = 0.25f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float s = 1f + 0.08f * Mathf.Sin(t / duration * Mathf.PI);
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
            pop = null;
        }
    }

    /// <summary>
    /// Textes des effets d'amélioration, en majuscules (police pixel sans minuscules).
    /// Ligne courte « actuel > prochain » avec l'unité, assez étroite pour tenir dans une ligne du panneau.
    /// </summary>
    public static class UpgradeFormat
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string Num(float v) => v.ToString("0.##", Inv);
        static string Pct(float v) => (v * 100f).ToString("0.#", Inv) + "%";

        /// <summary>Ex. « LOSS 20% > 18% », « TICKET 20 > 17 PTS », « +3 ON EACH 7 » au maximum.</summary>
        public static string EffectLine(GameManager game, UpgradeType type)
        {
            var up = game.Upgrades;
            int level = up.Level(type);
            bool maxed = up.IsMaxed(type);
            float now = up.Value(type);
            float next = maxed ? now : up.ValueAt(type, level + 1);

            switch (type)
            {
                case UpgradeType.Step:
                    return maxed ? $"+{Num(now)} PER COUNT" : $"+{Num(now)} > +{Num(next)} PER COUNT";
                case UpgradeType.Speed:
                    return maxed ? $"EVERY {Num(now)}S" : $"EVERY {Num(now)}S > {Num(next)}S";
                case UpgradeType.Focus:
                    return maxed ? $"INTERRUPT {Pct(now)}" : $"INTERRUPT {Pct(now)} > {Pct(next)}";
                case UpgradeType.BadLoser:
                    return maxed ? $"LOSS {Pct(now)}" : $"LOSS {Pct(now)} > {Pct(next)}";
                case UpgradeType.SmartScratch:
                {
                    // Prix réel du prochain ticket, avant et après l'amélioration.
                    int price = game.TicketPrice;
                    int nextPrice = Mathf.Max(game.Config.ticketMinPrice, price - Mathf.RoundToInt(next - now));
                    return maxed ? $"TICKET {price} PTS" : $"TICKET {price} > {nextPrice} PTS";
                }
                case UpgradeType.Bribe:
                    if (now <= 0f) return $"LOCKED > SKIP FOR {Num(next)}";
                    return maxed ? $"SKIP FOR {Num(now)} PTS" : $"SKIP {Num(now)} > {Num(next)} PTS";
                case UpgradeType.LuckySeven:
                    return maxed ? $"+{Num(now)} ON EACH 7" : $"+{Num(now)} > +{Num(next)} ON EACH 7";
                default:
                    return maxed ? Num(now) : $"{Num(now)} > {Num(next)}";
            }
        }
    }
}
