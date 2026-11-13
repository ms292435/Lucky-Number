using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Affiche le Croupier en deux parties indépendantes : la tête (chapeau, sourire, masse noire) et les mains.
    /// Chaque partie a sa pose normale, sa pose pendant une interruption et sa pose pendant l'offre de pot-de-vin ;
    /// une pose laissée vide = la pose normale de cette partie. Les poses d'événement (rire, colère…) peuvent changer
    /// la tête, les mains, ou les deux, pendant quelques secondes.
    ///
    /// Ancien mode (un seul bloc) : si Head et Hands sont vides, l'image unique et les poses « entières » sont utilisées.
    /// </summary>
    public class CroupierView : MonoBehaviour
    {
        [Serializable]
        public class EventPose
        {
            public CroupierEvent trigger;
            [Tooltip("Tête pendant cette pose (vide = ne change pas).")]
            public Sprite head;
            [Tooltip("Mains pendant cette pose (vide = ne change pas).")]
            public Sprite hands;
            [Tooltip("Ancien mode, Croupier d'un seul bloc.")]
            public Sprite sprite;
            [Tooltip("Durée d'affichage en secondes.")]
            public float duration = 1.5f;
        }

        [Serializable]
        public class HeadStage
        {
            [Tooltip("Score à partir duquel cette tête s'affiche (score actuel : en repassant en dessous, la tête redevient normale).")]
            public int score = 500;
            [Tooltip("Nouvelle tête normale à partir de ce score.")]
            public Sprite head;
        }

        [Header("Tête")]
        [SerializeField] Image head;
        [SerializeField] Sprite normalHead;
        [SerializeField] Sprite interruptHead;
        [SerializeField] Sprite bribeHead;
        [Tooltip("La tête normale change quand le score atteint ces paliers (ex. 500 : le Croupier s'énerve).")]
        [SerializeField] List<HeadStage> headStages = new List<HeadStage>();

        [Header("Mains")]
        [SerializeField] Image hands;
        [SerializeField] Sprite normalHands;
        [Tooltip("Mains pendant une interruption (vide = mains normales).")]
        [SerializeField] Sprite interruptHands;
        [Tooltip("Mains pendant l'offre de pot-de-vin (main tendue).")]
        [SerializeField] Sprite bribeHands;

        [Header("Poses d'événement")]
        [SerializeField] List<EventPose> eventPoses = new List<EventPose>();

        [Header("Ancien mode : Croupier d'un seul bloc")]
        [SerializeField] Image image;
        [SerializeField] Sprite normalPose;
        [SerializeField] Sprite interruptPose;
        [SerializeField] Sprite bribePose;

        GameManager game;
        EventPose timedPose;
        float timedPoseLeft;

        bool TwoParts => head != null || hands != null;

        void Awake()
        {
            if (image == null) image = GetComponent<Image>();
            // Poses normales non renseignées : on garde les images posées dans la scène, pour y revenir après les autres poses.
            if (normalHead == null && head != null) normalHead = head.sprite;
            if (normalHands == null && hands != null) normalHands = hands.sprite;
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
                if (pose.trigger != evt) continue;
                if (pose.head == null && pose.hands == null && pose.sprite == null) continue;
                timedPose = pose;
                timedPoseLeft = pose.duration;
                return;
            }
        }

        void Update()
        {
            if (game == null) return;
            if (timedPoseLeft > 0f) timedPoseLeft -= Time.deltaTime;

            var interruptions = game.Interruptions;
            bool bribe = interruptions != null && interruptions.Phase == InterruptionPhase.BribeOffer;
            bool interrupted = game.State == GameState.Interrupted;
            var timed = timedPoseLeft > 0f ? timedPose : null;

            if (TwoParts)
            {
                Show(head, Pick(StageHead(), interruptHead, bribeHead, timed?.head, bribe, interrupted));
                Show(hands, Pick(normalHands, interruptHands, bribeHands, timed?.hands, bribe, interrupted));
            }
            else Show(image, Pick(normalPose, interruptPose, bribePose, timed?.sprite, bribe, interrupted));
        }

        /// <summary>Tête du palier le plus haut que le score actuel dépasse (redescendre sous le palier = tête précédente).</summary>
        Sprite StageHead()
        {
            Sprite result = normalHead;
            int best = int.MinValue;
            foreach (var stage in headStages)
            {
                if (stage.head == null || game.Counter < stage.score || stage.score < best) continue;
                best = stage.score;
                result = stage.head;
            }
            return result;
        }

        /// <summary>Priorité : pot-de-vin, puis pose d'événement, puis interruption, sinon pose normale.</summary>
        static Sprite Pick(Sprite normal, Sprite interrupt, Sprite bribePart, Sprite timed, bool bribe, bool interrupted)
        {
            if (bribe && bribePart != null) return bribePart;
            if (timed != null) return timed;
            if (interrupted && interrupt != null) return interrupt;
            return normal;
        }

        static void Show(Image target, Sprite wanted)
        {
            // Tant qu'aucun sprite n'est assigné, on garde l'image provisoire.
            if (target == null || wanted == null || target.sprite == wanted) return;
            target.sprite = wanted;
            target.color = Color.white;
        }
    }
}
