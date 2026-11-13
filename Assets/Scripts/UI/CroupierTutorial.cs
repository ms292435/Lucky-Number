using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Le Croupier explique les règles en arrivant dans le casino, réplique par réplique, dans la boîte de dialogue.
    /// Le temps est en pause pendant l'explication. NEXT (ou un clic sur la boîte) = réplique suivante ; pas de SKIP.
    /// Ne se lance qu'en entrant par la porte de la scène d'introduction (pas en lançant directement la scène du jeu,
    /// sauf si « Run When Started Directly » est coché).
    /// GameUI ajoute ce composant tout seul s'il manque ; ajoute-le toi-même sur l'objet UI pour modifier les répliques.
    /// </summary>
    public class CroupierTutorial : MonoBehaviour
    {
        /// <summary>Mis à true par la scène d'introduction juste avant d'entrer dans le casino.</summary>
        public static bool RequestedByIntro;

        [Tooltip("Lancer l'explication même quand on lance directement la scène du jeu (pratique pour la tester).")]
        [SerializeField] bool runWhenStartedDirectly;
        [TextArea(1, 3)]
        [SerializeField] List<string> lines = new List<string>
        {
            "Ah, a new face. Welcome to my table.",
            "The rules are simple: reach 777. The house gives you points over time.",
            "You can spend your points over there on the right. Do it wisely !",
            "Sometimes I get bored and stop you for a little game. Lose, and I take a cut.",
            "At some point i'll give you some lottery tickets, if you are lucky enough you might win the jackpot !",
            "There will be a final game at the end. Win and you can go. Lose and ...",
            "Well, you'll see.",
            "Good luck. You will need it.",
        };

        GameManager game;
        CroupierDialogue dialogue;
        DialogueBox box;
        int index = -1;

        public bool Active => index >= 0;
        public bool OnLastLine => index == lines.Count - 1;

        IEnumerator Start()
        {
            bool run = RequestedByIntro || runWhenStartedDirectly;
            RequestedByIntro = false;
            game = GameManager.Instance;
            if (!run || game == null || lines.Count == 0) yield break;

            dialogue = game.GetComponentInChildren<CroupierDialogue>();
            box = FindAnyObjectByType<DialogueBox>();
            if (box != null) box.AdvanceRequested += Next;

            game.TutorialActive = true;   // pause tout de suite, même pendant l'image d'attente
            yield return null;            // laisse la scène se mettre en place
            while (SceneFadeIn.Active) yield return null;   // la salle apparaît d'abord, puis le Croupier parle
            index = 0;
            Say();
        }

        void OnDestroy()
        {
            if (box != null) box.AdvanceRequested -= Next;
        }

        public void Next()
        {
            if (!Active) return;
            index++;
            if (index >= lines.Count) Finish();
            else Say();
        }

        public void Skip()
        {
            if (Active) Finish();
        }

        void Say()
        {
            if (dialogue != null) dialogue.Say(lines[index]);
        }

        void Finish()
        {
            index = -1;
            if (game != null) game.TutorialActive = false;
        }
    }
}
