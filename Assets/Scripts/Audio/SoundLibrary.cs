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
