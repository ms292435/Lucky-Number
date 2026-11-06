using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Niveaux des améliorations. Logique pure, sans MonoBehaviour.</summary>
    public class UpgradeSystem
    {
        readonly Dictionary<UpgradeType, UpgradeDefinition> definitions = new Dictionary<UpgradeType, UpgradeDefinition>();
        readonly Dictionary<UpgradeType, int> levels = new Dictionary<UpgradeType, int>();

        public event Action<UpgradeType, int> LevelChanged;

        public IEnumerable<UpgradeDefinition> Definitions => definitions.Values;

        public UpgradeSystem(IEnumerable<UpgradeDefinition> defs)
        {
            foreach (var d in defs)
            {
                if (d == null) continue;
                definitions[d.type] = d;
                levels[d.type] = 0;
            }
        }

        public UpgradeDefinition Get(UpgradeType type) => definitions.TryGetValue(type, out var d) ? d : null;

        public int Level(UpgradeType type) => levels.TryGetValue(type, out var l) ? l : 0;

        public bool IsMaxed(UpgradeType type)
        {
            var d = Get(type);
            return d == null || Level(type) >= d.MaxLevel;
        }

        /// <summary>Prix du prochain niveau, ou -1 si l'amélioration est au max.</summary>
        public int NextPrice(UpgradeType type) => IsMaxed(type) ? -1 : Get(type).prices[Level(type)];

        /// <summary>Effet au niveau actuel.</summary>
        public float Value(UpgradeType type) => ValueAt(type, Level(type));

        public float ValueAt(UpgradeType type, int level)
        {
            var d = Get(type);
            if (d == null || d.values == null || d.values.Length == 0) return 0f;
            return d.values[Mathf.Clamp(level, 0, d.values.Length - 1)];
        }

        /// <summary>Toutes les améliorations au niveau max (condition du Jour de chance).</summary>
        public bool AllMaxed
        {
            get
            {
                if (definitions.Count == 0) return false;
                foreach (var type in definitions.Keys)
                    if (!IsMaxed(type)) return false;
                return true;
            }
        }

        public void LevelUp(UpgradeType type)
        {
            if (IsMaxed(type)) return;
            levels[type] = Level(type) + 1;
            LevelChanged?.Invoke(type, levels[type]);
        }
    }
}
