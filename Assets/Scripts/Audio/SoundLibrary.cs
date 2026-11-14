using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Les effets sonores du jeu.</summary>
    public enum Sfx
    {
        CountTick, ButtonClick, PrimeTicket, SevenBonus, UpgradeBuy, Denied,
        CroupierStop, CardDeal, CardFlip, DiceHit, SlotSpin, ReelStop, CupSwish, CoinFlip,
        MiniGameWin, MiniGameLose, Scratch, Jackpot, Victory, CoinLose, LuckyDay, CroupierTalk,
        DiceRoll,   // lancer des dés (une fois par lancer)
        CoinDrop,   // un jeton qui tombe sur la table
        CoinSuction, // les jetons perdus aspirés par le Croupier
        SlotWin,    // machine à sous gagnée (à la place du son de victoire générique)
    }

    /// <summary>
    /// Bibliothèque des sons : un ou plusieurs clips par effet (tiré au hasard), volume et variation de hauteur,
    /// plus la musique d'ambiance. Modifiable dans l'inspecteur : glisse un autre clip pour remplacer un son.
    /// </summary>
    [CreateAssetMenu(menuName = "Lucky Number/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Sfx id;
            [Tooltip("Plusieurs clips = un tiré au hasard à chaque fois.")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Hauteur tirée entre ces deux valeurs (1 = normale) : évite la lassitude des sons répétés.")]
            public Vector2 pitch = new Vector2(1f, 1f);
            /// <summary>
            /// Début du premier vrai bruit de chaque clip, en secondes (calculé à chaque build par l'éditeur :
            /// la version navigateur ne peut pas lire le contenu d'un son pour le trouver elle-même).
            /// </summary>
            [HideInInspector] public float[] startOffsets;
        }

        [Tooltip("Ce qui compte comme « vrai bruit » au début d'un effet : part du volume le plus fort du son (0,2 = 20 %).")]
        [Range(0.01f, 0.8f)] public float silenceThreshold = 0.2f;

        /// <summary>Début du premier vrai bruit du son, un peu avant pour garder l'attaque (0 si le son n'est pas lisible).</summary>
        public static float ComputeStartOffset(AudioClip clip, float threshold)
        {
            if (clip == null || clip.loadType != AudioClipLoadType.DecompressOnLoad) return 0f;
            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return 0f;
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) return 0f;
            float peak = 0f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float limit = peak * threshold;
            for (int i = 0; i < data.Length; i++)
                if (Mathf.Abs(data[i]) >= limit)
                    return Mathf.Max(0f, (float)(i / clip.channels) / clip.frequency - 0.02f);
            return 0f;
        }

        [Header("Musique d'ambiance")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        [Header("Effets")]
        public List<Entry> entries = new List<Entry>();

        public Entry Get(Sfx id)
        {
            foreach (var e in entries)
                if (e != null && e.id == id) return e;
            return null;
        }
    }
}
