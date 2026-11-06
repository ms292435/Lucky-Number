using System;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Base de tous les mini-jeux. Un mini-jeu démarre avec Begin() et appelle Finish(gagné ?) quand il est terminé.
    /// Pour en ajouter un : hériter de cette classe et placer le composant sous l'objet "MiniGames".
    /// </summary>
    public abstract class MiniGameBase : MonoBehaviour
    {
        [Tooltip("Coché quand le mini-jeu a son visuel dans l'interface : le prototype (IMGUI) ne le dessine plus.")]
        [SerializeField] bool hasCustomView;

        Action<bool> onFinished;

        public abstract string DisplayName { get; }
        public bool HasCustomView => hasCustomView;
        public bool IsRunning { get; private set; }

        public void Begin(Action<bool> onFinished)
        {
            this.onFinished = onFinished;
            IsRunning = true;
            OnBegin();
        }

        /// <summary>À appeler par le mini-jeu quand le joueur a vu le résultat.</summary>
        protected void Finish(bool playerWon)
        {
            if (!IsRunning) return;
            IsRunning = false;
            var callback = onFinished;
            onFinished = null;
            OnEnd();
            callback?.Invoke(playerWon);
        }

        /// <summary>Arrêt forcé, sans résultat.</summary>
        public void Abort()
        {
            IsRunning = false;
            onFinished = null;
            OnEnd();
        }

        protected abstract void OnBegin();
        protected virtual void OnEnd() { }

        /// <summary>Interface de prototype (IMGUI), dessinée par DebugGameUI. À remplacer par la vraie UI.</summary>
        public virtual void DrawDebugGUI() { }
    }
}
