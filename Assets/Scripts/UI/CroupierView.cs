using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Affiche la bonne pose du Croupier : normale, « stop » pendant une interruption,
    /// et des poses temporaires optionnelles liées à des événements (rire, colère…).
    /// Pour ajouter une pose : glisser le sprite dans « Poses d'événement » avec son déclencheur.
    /// </summary>
    public class CroupierView : MonoBehaviour
    {
        [Serializable]
        public class EventPose
        {
            public CroupierEvent trigger;
            public Sprite sprite;
            [Tooltip("Durée d'affichage en secondes.")]
            public float duration = 1.5f;
        }

        [SerializeField] Image image;
        [SerializeField] Sprite normalPose;
        [Tooltip("Pose pendant une interruption (main tendue pour dire d'arrêter de compter).")]
        [SerializeField] Sprite interruptPose;
        [Tooltip("Pose quand il propose le pot-de-vin (main tendue).")]
        [SerializeField] Sprite bribePose;
        [SerializeField] List<EventPose> eventPoses = new List<EventPose>();

        GameManager game;
        Sprite timedPose;
        float timedPoseLeft;

        void Awake()
        {
            if (image == null) image = GetComponent<Image>();
            // Pose normale non renseignée : on garde l'image posée dans la scène, pour y revenir après les autres poses.
            if (normalPose == null && image != null) normalPose = image.sprite;
        }

        void Start()
        {
            game = GameManager.Instance;
            if (game != null) game.CroupierEventRaised += OnCroupierEvent;
        }

        void OnDestroy()
        {
            if (game != null) game.CroupierEventRaised -= OnCroupierEvent;
        }

        void OnCroupierEvent(CroupierEvent evt)
        {
            foreach (var pose in eventPoses)
            {
                if (pose.trigger != evt || pose.sprite == null) continue;
                timedPose = pose.sprite;
                timedPoseLeft = pose.duration;
                return;
            }
        }

        void Update()
        {
            if (image == null || game == null) return;
            if (timedPoseLeft > 0f) timedPoseLeft -= Time.deltaTime;

            Sprite wanted = normalPose;
            var interruptions = game.Interruptions;
            if (bribePose != null && interruptions != null && interruptions.Phase == InterruptionPhase.BribeOffer) wanted = bribePose;
            else if (timedPoseLeft > 0f && timedPose != null) wanted = timedPose;
            else if (game.State == GameState.Interrupted && interruptPose != null) wanted = interruptPose;

            // Tant qu'aucun sprite n'est assigné, on garde le rectangle provisoire.
            if (wanted != null && image.sprite != wanted)
            {
                image.sprite = wanted;
                image.color = Color.white;
            }
        }
    }
}
