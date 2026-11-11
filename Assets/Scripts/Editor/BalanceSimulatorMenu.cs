using UnityEditor;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Simuler l'équilibrage » : joue 2 000 parties par type de joueur
    /// avec les valeurs actuelles de GameConfig et affiche la durée dans la Console.
    /// </summary>
    public static class BalanceSimulatorMenu
    {
        const int GamesPerStrategy = 2000;

        [MenuItem("Lucky Number/Simuler l'équilibrage", false, 0)]
        static void Simulate()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            if (config == null)
            {
                Debug.LogWarning("[Lucky Number] Assets/Data/GameConfig.asset introuvable. Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 1. Configurer le jeu ».");
                return;
            }

            var rules = BalanceSimulator.Rules.From(config);
            var player = new BalanceSimulator.PlayerModel();
            var report = new System.Text.StringBuilder();
            report.AppendLine($"[Lucky Number] Simulation : {GamesPerStrategy} parties par joueur, " +
                              $"mini-jeux gagnés à {player.miniGameWinRate * 100f:0} %, {player.miniGameSeconds:0} s par mini-jeu.");

            foreach (BalanceSimulator.Strategy s in System.Enum.GetValues(typeof(BalanceSimulator.Strategy)))
                report.AppendLine(BalanceSimulator.Run(rules, player, s, GamesPerStrategy, 777).ToString());

            Debug.Log(report.ToString(), config);
        }
    }
}
