using System;
using System.Collections.Generic;
using System.Linq;

namespace LuckyNumber
{
    /// <summary>
    /// Simule des parties complètes avec des joueurs automatiques pour estimer la durée d'une partie.
    /// Indépendant de la scène : utilisable depuis un menu de l'éditeur ou un test.
    /// </summary>
    public static class BalanceSimulator
    {
        public enum Strategy
        {
            /// <summary>N'achète rien, ne gratte rien : fonce vers 776.</summary>
            Rusher,
            /// <summary>Achète les améliorations utiles tant qu'il est loin de 776, gratte quelques tickets.</summary>
            Balanced,
            /// <summary>Achète tout dès que possible pour obtenir le Jour de chance.</summary>
            Completionist
        }

        /// <summary>Valeurs de la partie (copiées de GameConfig).</summary>
        public class Rules
        {
            public int finalThreshold = 776;
            public int interruptionGracePoints = 27;
            public float coinFlipLossPercent = 0.5f;
            public int ticketBasePrice = 20;
            public int ticketPriceIncrement = 1;
            public int ticketMinPrice = 7;
            public float ticketWinChance = 0.01f;
            public List<UpgradeDefinition> upgrades;

            public static Rules From(GameConfig c) => new Rules
            {
                finalThreshold = c.finalThreshold,
                interruptionGracePoints = c.interruptionGracePoints,
                coinFlipLossPercent = c.coinFlipLossPercent,
                ticketBasePrice = c.ticketBasePrice,
                ticketPriceIncrement = c.ticketPriceIncrement,
                ticketMinPrice = c.ticketMinPrice,
                ticketWinChance = c.ticketWinChance,
                upgrades = c.upgrades,
            };
        }

        /// <summary>Hypothèses sur le joueur réel (ce que le code du jeu ne connaît pas).</summary>
        public class PlayerModel
        {
            public float miniGameWinRate = 0.5f;
            public float miniGameSeconds = 15f;
            public float coinFlipSeconds = 6f;
            /// <summary>Temps passé dans un écran spécial (le comptage est en pause, mais le joueur réel y passe du temps).</summary>
            public float screenVisitSeconds = 4f;
            public float scratchSeconds = 3f;
            /// <summary>Le joueur Équilibré n'achète plus d'amélioration au-delà de ce compteur.</summary>
            public int balancedStopBuyingAt = 550;
            public float maxGameSeconds = 3 * 3600f;
        }

        public class GameResult
        {
            public float totalSeconds;
            public float countingSeconds;
            public float miniGameSeconds;
            public int interruptions;
            public int miniGamesLost;
            public int bribesPaid;
            public int coinFlips;
            public int upgradesBought;
            public int ticketsScratched;
            public int lotteryJackpots;
            public bool luckyDay;
            public bool timedOut;
        }

        public class Summary
        {
            public Strategy strategy;
            public int games;
            public float meanMinutes, medianMinutes, p10Minutes, p90Minutes;
            public float meanCountingShare;
            public float meanInterruptions, meanMiniGamesLost, meanCoinFlips, meanUpgrades, meanTickets;
            public float jackpotRate, luckyDayRate, timeoutRate;

            public override string ToString() =>
                $"{strategy,-14} médiane {medianMinutes:0.0} min (10 % : {p10Minutes:0.0}, moy. {meanMinutes:0.0}, 90 % : {p90Minutes:0.0}) · " +
                $"comptage {meanCountingShare * 100f:0} % du temps · interruptions {meanInterruptions:0.0} (perdues {meanMiniGamesLost:0.0}) · " +
                $"pile ou face {meanCoinFlips:0.0} · améliorations {meanUpgrades:0.0} · tickets grattés {meanTickets:0.0} · " +
                $"parties avec jackpot {jackpotRate * 100f:0.#} % · jour de chance {luckyDayRate * 100f:0} %" +
                (timeoutRate > 0 ? $" · parties interminables {timeoutRate * 100f:0.#} %" : "");
        }

        static readonly UpgradeType[] BalancedPriority =
        {
            UpgradeType.Speed, UpgradeType.Step, UpgradeType.LuckySeven, UpgradeType.Focus, UpgradeType.BadLoser
        };

        public static Summary Run(Rules rules, PlayerModel player, Strategy strategy, int games, int seed)
        {
            var rng = new Random(seed);
            var results = new List<GameResult>(games);
            for (int i = 0; i < games; i++) results.Add(PlayGame(rules, player, strategy, rng));

            var minutes = results.Select(r => r.totalSeconds / 60f).OrderBy(m => m).ToList();
            float Pct(float p) => minutes[Math.Min(minutes.Count - 1, (int)(p * minutes.Count))];

            return new Summary
            {
                strategy = strategy,
                games = games,
                meanMinutes = minutes.Average(),
                medianMinutes = Pct(0.5f),
                p10Minutes = Pct(0.1f),
                p90Minutes = Pct(0.9f),
                meanCountingShare = results.Average(r => r.countingSeconds / Math.Max(1f, r.totalSeconds)),
                meanInterruptions = (float)results.Average(r => r.interruptions),
                meanMiniGamesLost = (float)results.Average(r => r.miniGamesLost),
                meanCoinFlips = (float)results.Average(r => r.coinFlips),
                meanUpgrades = (float)results.Average(r => r.upgradesBought),
                meanTickets = (float)results.Average(r => r.ticketsScratched),
                jackpotRate = results.Count(r => r.lotteryJackpots > 0) / (float)games,
                luckyDayRate = results.Count(r => r.luckyDay) / (float)games,
                timeoutRate = results.Count(r => r.timedOut) / (float)games,
            };
        }

        public static GameResult PlayGame(Rules rules, PlayerModel player, Strategy strategy, Random rng)
        {
            var upgrades = new UpgradeSystem(rules.upgrades);
            var visitedPrimes = new HashSet<int>();
            var r = new GameResult();
            int counter = 0, tickets = 0, scratchCount = 0, totalEarned = 0;
            bool luckyDay = false;

            int Step() => Math.Max(1, (int)Math.Round(upgrades.Value(UpgradeType.Step)));
            int TicketPrice() => Math.Max(rules.ticketMinPrice,
                rules.ticketBasePrice + rules.ticketPriceIncrement * scratchCount - (int)Math.Round(upgrades.Value(UpgradeType.SmartScratch)));

            bool Buy(UpgradeType t)
            {
                int price = upgrades.NextPrice(t);
                if (price <= 0 || counter < price) return false;
                counter -= price;
                upgrades.LevelUp(t);
                r.upgradesBought++;
                if (!luckyDay && upgrades.AllMaxed) luckyDay = true;
                return true;
            }

            void Shop()
            {
                bool visited = false;
                if (strategy == Strategy.Completionist)
                {
                    // Achète l'amélioration la moins chère tant qu'il peut.
                    while (true)
                    {
                        UpgradeType? cheapest = null;
                        int best = int.MaxValue;
                        foreach (var d in upgrades.Definitions)
                        {
                            int p = upgrades.NextPrice(d.type);
                            if (p > 0 && p < best) { best = p; cheapest = d.type; }
                        }
                        if (cheapest == null || !Buy(cheapest.Value)) break;
                        visited = true;
                    }
                }
                else if (strategy == Strategy.Balanced && counter < player.balancedStopBuyingAt)
                {
                    foreach (var t in BalancedPriority)
                    {
                        if (Buy(t)) { visited = true; break; }
                    }
                }
                if (visited) r.totalSeconds += player.screenVisitSeconds;

                // Tickets : le joueur Équilibré gratte tant que c'est bon marché.
                if (strategy == Strategy.Balanced && tickets > 0 && TicketPrice() <= 25 && counter > 100 + TicketPrice())
                {
                    r.totalSeconds += player.screenVisitSeconds;
                    while (tickets > 0 && TicketPrice() <= 25 && counter > 100 + TicketPrice())
                    {
                        counter -= TicketPrice();
                        tickets--;
                        scratchCount++;
                        r.ticketsScratched++;
                        r.totalSeconds += player.scratchSeconds;
                        if (rng.NextDouble() < rules.ticketWinChance)
                        {
                            // Jackpot : direction 776, le prochain comptage déclenche le pile ou face.
                            r.lotteryJackpots++;
                            counter = rules.finalThreshold;
                            return;
                        }
                    }
                }
            }

            while (r.totalSeconds < player.maxGameSeconds)
            {
                // Un comptage
                float interval = Math.Max(0.05f, upgrades.Value(UpgradeType.Speed));
                r.totalSeconds += interval;
                r.countingSeconds += interval;
                // Même règle que le jeu : chaque nombre franchi compte (tickets et multiples de 7).
                int start = counter;
                int target = Math.Min(counter + Step(), rules.finalThreshold);
                int bonus = (int)Math.Round(upgrades.Value(UpgradeType.LuckySeven));
                for (int n = start + 1; n <= target; n++)
                {
                    if (NumberUtils.IsPrime(n) && visitedPrimes.Add(n)) tickets++;
                    if (bonus > 0 && n % 7 == 0) target = Math.Min(target + bonus, rules.finalThreshold);
                }
                totalEarned += target - start;
                counter = target;

                if (counter >= rules.finalThreshold)
                {
                    r.coinFlips++;
                    r.totalSeconds += player.coinFlipSeconds;
                    if (rng.NextDouble() < 0.5) break;
                    counter -= (int)Math.Round(counter * rules.coinFlipLossPercent);
                    continue;
                }

                // Interruption
                float chance = luckyDay || totalEarned < rules.interruptionGracePoints ? 0f : upgrades.Value(UpgradeType.Focus);
                if (rng.NextDouble() < chance)
                {
                    r.interruptions++;
                    float lossPct = upgrades.Value(UpgradeType.BadLoser);
                    int bribe = (int)Math.Round(upgrades.Value(UpgradeType.Bribe));
                    float expectedLoss = (1f - player.miniGameWinRate) * lossPct * counter;
                    if (bribe > 0 && counter >= bribe && bribe < expectedLoss)
                    {
                        counter -= bribe;
                        r.bribesPaid++;
                        r.totalSeconds += 2f;
                    }
                    else
                    {
                        r.totalSeconds += player.miniGameSeconds;
                        r.miniGameSeconds += player.miniGameSeconds;
                        if (rng.NextDouble() >= player.miniGameWinRate)
                        {
                            r.miniGamesLost++;
                            counter -= (int)Math.Round(counter * lossPct);
                        }
                    }
                }

                if (strategy != Strategy.Rusher) Shop();
            }

            r.timedOut = r.totalSeconds >= player.maxGameSeconds;
            r.luckyDay = luckyDay;
            return r;
        }
    }
}
