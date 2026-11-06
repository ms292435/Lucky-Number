using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public enum UpgradeType
    {
        Step,           // 1. Pas
        Speed,          // 2. Vitesse
        Focus,          // 3. Concentration
        BadLoser,       // 4. Mauvais perdant
        SmartScratch,   // 5. Grattage malin
        Bribe,          // 6. Pot-de-vin
        LuckySeven      // 7. Sept porte-bonheur
    }

    /// <summary>
    /// Une amélioration : values[niveau] donne l'effet, prices[niveau] le prix du niveau suivant.
    /// values doit donc contenir prices.Length + 1 éléments (le niveau 0 = valeur de départ).
    /// </summary>
    [Serializable]
    public class UpgradeDefinition
    {
        public UpgradeType type;
        public string displayName;
        [TextArea] public string description;
        public float[] values;
        public int[] prices;

        public int MaxLevel => prices != null ? prices.Length : 0;

        public UpgradeDefinition(UpgradeType type, string displayName, string description, float[] values, int[] prices)
        {
            this.type = type;
            this.displayName = displayName;
            this.description = description;
            this.values = values;
            this.prices = prices;
        }
    }

    /// <summary>
    /// Toutes les valeurs d'équilibrage du jeu. Modifiable dans l'éditeur sans toucher au code.
    /// </summary>
    [CreateAssetMenu(menuName = "Lucky Number/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Objectif")]
        public int target = 777;
        [Tooltip("Le compteur s'arrête ici et le joueur doit jouer le pile ou face.")]
        public int finalThreshold = 776;

        [Header("Interruptions")]
        [Tooltip("Le Croupier ne peut pas interrompre tant que le joueur n'a pas gagné ce total de points en comptant (dépenses non déduites).")]
        public int interruptionGracePoints = 27;

        [Header("Pertes")]
        [Range(0f, 1f)] public float coinFlipLossPercent = 0.5f;

        [Header("Tickets de loto (nombres premiers)")]
        public int ticketBasePrice = 20;
        public int ticketPriceIncrement = 1;
        public int ticketMinPrice = 7;
        [Range(0f, 1f)] public float ticketWinChance = 0.01f;

        [Header("Piège à 776")]
        public string trapName = "???";
        [TextArea] public string trapDescription = "Changes everything.";
        public int trapPrice = 776;

        [Header("Améliorations")]
        public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();

        void Reset() => ApplyDesignDefaults();

        /// <summary>Remplit les valeurs de la fiche de game design.</summary>
        public void ApplyDesignDefaults()
        {
            target = 777;
            finalThreshold = 776;
            interruptionGracePoints = 27;
            coinFlipLossPercent = 0.5f;
            ticketBasePrice = 20;
            ticketPriceIncrement = 1;
            ticketMinPrice = 7;
            ticketWinChance = 0.01f;
            trapName = "???";
            trapDescription = "Changes everything.";
            trapPrice = 776;
            upgrades = DefaultUpgrades();
        }

        /// <summary>Les 7 améliorations de la fiche de game design.</summary>
        public static List<UpgradeDefinition> DefaultUpgrades()
        {
            return new List<UpgradeDefinition>
            {
                new UpgradeDefinition(UpgradeType.Step, "Bigger Steps", "Each count adds more points: count by 2, then by 3...",
                    new[] { 1f, 2f, 3f, 4f, 5f }, new[] { 27, 77, 177, 277 }),
                new UpgradeDefinition(UpgradeType.Speed, "Speed", "Less time between two counts, so you count faster.",
                    new[] { 1f, 0.8f, 0.65f, 0.5f, 0.4f }, new[] { 17, 57, 127, 227 }),
                new UpgradeDefinition(UpgradeType.Focus, "Focus", "Lower chance that the Croupier stops you for a mini-game at each count.",
                    new[] { 0.04f, 0.035f, 0.03f, 0.025f, 0.02f, 0.015f }, new[] { 27, 47, 87, 147, 217 }),
                new UpgradeDefinition(UpgradeType.BadLoser, "Sore Loser", "When you lose a mini-game, you lose a smaller part of your points.",
                    new[] { 0.2f, 0.18f, 0.16f, 0.14f, 0.12f, 0.1f }, new[] { 17, 37, 67, 107, 167 }),
                new UpgradeDefinition(UpgradeType.SmartScratch, "Smart Scratcher", "Scratching a lottery ticket costs fewer points.",
                    new[] { 0f, 3f, 6f, 9f }, new[] { 37, 77, 137 }),
                new UpgradeDefinition(UpgradeType.Bribe, "Bribe", "When the Croupier stops you, pay him points to skip the mini-game.",
                    new[] { 0f, 77f, 57f, 37f }, new[] { 47, 97, 157 }),
                new UpgradeDefinition(UpgradeType.LuckySeven, "Lucky Sevens", "Bonus points each time your count passes 7, 14, 21, 28...",
                    new[] { 0f, 1f, 2f, 3f }, new[] { 17, 47, 97 }),
            };
        }

        void OnValidate()
        {
            foreach (var u in upgrades)
            {
                if (u == null) continue;
                int expected = u.MaxLevel + 1;
                if (u.values == null || u.values.Length != expected)
                    Debug.LogWarning($"[GameConfig] {u.displayName} : il faut {expected} valeurs pour {u.MaxLevel} prix.", this);
            }
        }
    }
}
