using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Tickets de loto : un ticket au premier passage sur chaque nombre premier,
    /// gratter coûte des points (prix de base + 1 par grattage).
    /// </summary>
    public class LotterySystem
    {
        readonly GameConfig config;
        readonly HashSet<int> visitedPrimes = new HashSet<int>();

        public int Tickets { get; private set; }
        public int ScratchCount { get; private set; }
        public int VisitedPrimeCount => visitedPrimes.Count;

        public LotterySystem(GameConfig config) => this.config = config;

        /// <summary>Donne un ticket si n est premier et n'a jamais été visité.</summary>
        public bool TryGrantTicket(int n)
        {
            if (!NumberUtils.IsPrime(n) || !visitedPrimes.Add(n)) return false;
            Tickets++;
            return true;
        }

        public int GetPrice(int discount)
        {
            int price = config.ticketBasePrice + config.ticketPriceIncrement * ScratchCount - discount;
            return Mathf.Max(config.ticketMinPrice, price);
        }

        /// <summary>Consomme un ticket et renvoie true s'il est gagnant. Le paiement est géré par l'appelant.</summary>
        public bool Scratch()
        {
            if (Tickets <= 0) return false;
            Tickets--;
            ScratchCount++;
            return Random.value < config.ticketWinChance;
        }

        /// <summary>Nombres premiers déjà dépassés sur lesquels le compteur ne s'est jamais arrêté.</summary>
        public int MissedPrimes(int highestReached) =>
            Mathf.Max(0, NumberUtils.CountPrimesUpTo(highestReached) - visitedPrimes.Count);
    }
}
