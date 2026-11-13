using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Fenêtre « Lucky Number > Tests en jeu » : pendant que le jeu tourne (Play), change le score d'un clic
    /// pour vérifier les paliers (tête du Croupier à 500, répliques à 100/300/500/700, pile ou face à 777…),
    /// lance un mini-jeu ou une nouvelle partie. N'existe que dans l'éditeur : rien de tout ça n'est dans le jeu final.
    /// </summary>
    public class PlayTestWindow : EditorWindow
    {
        static readonly int[] Presets = { 0, 100, 300, 499, 500, 700, 777 };
        int customScore = 500;

        [MenuItem("Lucky Number/Tests en jeu", false, 1)]
        static void Open() => GetWindow<PlayTestWindow>("Tests en jeu");

        // Rafraîchit l'affichage pendant le jeu (score, tête…).
        void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Lance le jeu (Play) pour utiliser ces tests.", MessageType.Info);
                return;
            }
            var game = GameManager.Instance;
            if (game == null)
            {
                EditorGUILayout.HelpBox("Pas de GameManager dans la scène ouverte (ouvre SampleScene, ou entre dans le casino depuis l'intro).", MessageType.Warning);
                return;
            }

            // État actuel.
            EditorGUILayout.LabelField("Score", $"{game.Counter}  (plus haut atteint : {game.HighestReached})", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("État", game.State.ToString());
            EditorGUILayout.LabelField("Tête du Croupier", CurrentHead());
            EditorGUILayout.Space();

            // Paliers.
            EditorGUILayout.LabelField("Aller au score", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
                foreach (int score in Presets)
                    if (GUILayout.Button(score.ToString())) game.DebugSetScore(score);

            using (new EditorGUILayout.HorizontalScope())
            {
                customScore = EditorGUILayout.IntField(customScore, GUILayout.Width(60));
                if (GUILayout.Button("Mettre ce score")) game.DebugSetScore(customScore);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("-50")) game.DebugSetScore(game.Counter - 50);
                if (GUILayout.Button("-10")) game.DebugSetScore(game.Counter - 10);
                if (GUILayout.Button("+10")) game.DebugSetScore(game.Counter + 10);
                if (GUILayout.Button("+50")) game.DebugSetScore(game.Counter + 50);
            }
            EditorGUILayout.HelpBox("La tête suit le score actuel : sous 500, elle doit redevenir normale. " +
                                    "« Nouvelle partie » remet tout à zéro.", MessageType.None);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Autres", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Mini-jeu au hasard")) game.DebugInterrupt();
                if (GUILayout.Button("Nouvelle partie")) game.StartNewGame();
            }
            EditorGUILayout.LabelField("Lancer un mini-jeu précis", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                MiniGameButton<BlackjackMiniGame>(game, "Blackjack");
                MiniGameButton<DiceMiniGame>(game, "Dés");
                MiniGameButton<ShellGameMiniGame>(game, "Bonneteau");
                MiniGameButton<SlotMachineMiniGame>(game, "Machine à sous");
            }
            if (game.State != GameState.Counting)
                EditorGUILayout.HelpBox("Un mini-jeu ne se lance que pendant le jeu normal (pas pendant un autre mini-jeu, les tickets, le pile ou face ou l'explication des règles).", MessageType.None);
            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Gagner la partie (voir la fin)")) game.DebugWin();
            }
        }

        static void MiniGameButton<T>(GameManager game, string label) where T : MiniGameBase
        {
            var miniGame = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            using (new EditorGUI.DisabledScope(miniGame == null))
                if (GUILayout.Button(label)) game.DebugInterrupt(miniGame);
        }

        static string CurrentHead()
        {
            var view = Object.FindAnyObjectByType<CroupierView>();
            var head = view != null ? view.transform.Find("Head")?.GetComponent<Image>() : null;
            if (head == null) head = view != null ? view.GetComponent<Image>() : null;
            return head != null && head.sprite != null ? head.sprite.name : "(aucune)";
        }
    }
}
