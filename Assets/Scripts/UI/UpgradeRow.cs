using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Une ligne du panneau des améliorations. Se met à jour toute seule à partir du GameManager.
    /// Le visuel (fond, icône, bouton) se change librement : seules les références comptent.
    /// </summary>
    public class UpgradeRow : MonoBehaviour
    {
        public UpgradeType type;

        [Header("Références (optionnelles sauf le bouton)")]
        public Image icon;
        public Text nameText;
        public Text levelText;
        public Text effectText;
        public Button buyButton;
        public Text priceText;

        GameManager game;

        void Start()
        {
            game = GameManager.Instance;
            if (buyButton != null) buyButton.onClick.AddListener(() => game?.TryBuyUpgrade(type));
        }

        void Update()
        {
            if (game == null || game.Upgrades == null) return;
            var def = game.Upgrades.Get(type);
            if (def == null) return;

            int level = game.Upgrades.Level(type);
            bool maxed = game.Upgrades.IsMaxed(type);

            if (nameText != null) nameText.text = def.displayName;
            if (levelText != null) levelText.text = maxed ? "MAX" : $"Lv {level}/{def.MaxLevel}";
            if (effectText != null)
            {
                string effect = UpgradeFormat.Value(type, game.Upgrades.Value(type));
                if (!maxed) effect += " > " + UpgradeFormat.Value(type, game.Upgrades.ValueAt(type, level + 1));
                effectText.text = effect;
            }
            if (priceText != null) priceText.text = maxed ? "MAX" : game.Upgrades.NextPrice(type).ToString();
            if (buyButton != null) buyButton.interactable = game.CanBuyUpgrade(type);
        }
    }

    /// <summary>Texte des effets d'amélioration, partagé par l'interface et le prototype.</summary>
    public static class UpgradeFormat
    {
        public static string Value(UpgradeType type, float v) => type switch
        {
            UpgradeType.Step => $"{v:0} per count",
            UpgradeType.Speed => $"{v:0.##} s",
            UpgradeType.Focus => $"{v * 100f:0.#}% interrupt",
            UpgradeType.BadLoser => $"-{v * 100f:0}% on loss",
            UpgradeType.SmartScratch => v > 0 ? $"-{v:0} pts/ticket" : "no discount",
            UpgradeType.Bribe => v > 0 ? $"pay {v:0} pts" : "locked",
            UpgradeType.LuckySeven => v > 0 ? $"+{v:0} on 7s" : "no bonus",
            _ => v.ToString("0.##")
        };
    }
}
