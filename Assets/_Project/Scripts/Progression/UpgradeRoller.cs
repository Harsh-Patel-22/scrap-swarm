using System;
using System.Collections.Generic;
using ScrapSwarm.Data;

namespace ScrapSwarm.Progression
{
    /// <summary>Whether a candidate is a passive upgrade or a weapon.</summary>
    public enum UpgradeKind
    {
        Passive,
        Weapon,
    }

    /// <summary>What a level-up card does when picked.</summary>
    public enum OfferType
    {
        Passive,
        WeaponLevelUp,
        NewWeapon,
        Coins,
        Heal,
    }

    /// <summary>
    /// Something that could appear on a level-up card, described with plain values so the roller
    /// needs no ScriptableObjects or scene objects (and is easy to test).
    /// </summary>
    public readonly struct UpgradeCandidate
    {
        public readonly string Id;
        public readonly UpgradeKind Kind;
        public readonly Rarity Rarity;

        /// <summary>0 means not owned yet.</summary>
        public readonly int CurrentLevel;

        public readonly int MaxLevel;

        public UpgradeCandidate(string id, UpgradeKind kind, Rarity rarity, int currentLevel, int maxLevel)
        {
            Id = id;
            Kind = kind;
            Rarity = rarity;
            CurrentLevel = currentLevel;
            MaxLevel = maxLevel;
        }
    }

    /// <summary>One card on the level-up screen.</summary>
    public readonly struct UpgradeOffer
    {
        public readonly OfferType Type;

        /// <summary>The candidate's id, or null for the Coins and Heal fallback cards.</summary>
        public readonly string Id;

        /// <summary>Level before picking (0 for a new weapon). The card shows "Lv FromLevel → FromLevel + 1".</summary>
        public readonly int FromLevel;

        public UpgradeOffer(OfferType type, string id, int fromLevel)
        {
            Type = type;
            Id = id;
            FromLevel = fromLevel;
        }
    }

    /// <summary>
    /// Picks the level-up cards. Rules (spec 4.5):
    /// 3 distinct options; nothing already at max level; weighted by rarity (Common 60, Rare 30, Epic 10);
    /// unowned weapons only while fewer than 4 weapons are owned; empty slots filled with +25 coins / Heal 30 %.
    /// Takes a System.Random so a fixed seed gives the same cards every time, which the tests rely on.
    /// </summary>
    public class UpgradeRoller
    {
        public const int OptionCount = 3;
        public const int MaxWeapons = 4;

        private readonly Random random;

        // Reused between rolls so a level-up doesn't allocate a new list.
        private readonly List<UpgradeCandidate> valid = new List<UpgradeCandidate>(32);

        public UpgradeRoller(Random random)
        {
            this.random = random;
        }

        public static int WeightOf(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return 60;
                case Rarity.Rare: return 30;
                case Rarity.Epic: return 10;
                default: return 0;
            }
        }

        /// <summary>Clears <paramref name="results"/> and fills it with exactly <see cref="OptionCount"/> offers.</summary>
        public void Roll(IReadOnlyList<UpgradeCandidate> candidates, int ownedWeaponCount, List<UpgradeOffer> results)
        {
            results.Clear();
            CollectValid(candidates, ownedWeaponCount);

            // Weighted pick without replacement: each pick is removed from the pool, so options are distinct.
            while (results.Count < OptionCount && valid.Count > 0)
            {
                int index = PickWeightedIndex();
                results.Add(ToOffer(valid[index]));

                // Swap-remove; the order of the pool doesn't matter.
                valid[index] = valid[valid.Count - 1];
                valid.RemoveAt(valid.Count - 1);
            }

            // Not enough real options (late in a run): fill with the fallback cards, alternating Coins and Heal.
            int fallback = 0;
            while (results.Count < OptionCount)
            {
                OfferType type = fallback % 2 == 0 ? OfferType.Coins : OfferType.Heal;
                results.Add(new UpgradeOffer(type, null, 0));
                fallback++;
            }
        }

        private void CollectValid(IReadOnlyList<UpgradeCandidate> candidates, int ownedWeaponCount)
        {
            valid.Clear();
            bool canTakeNewWeapon = ownedWeaponCount < MaxWeapons;

            for (int i = 0; i < candidates.Count; i++)
            {
                UpgradeCandidate candidate = candidates[i];

                if (candidate.CurrentLevel >= candidate.MaxLevel)
                {
                    continue; // already maxed
                }

                bool isNewWeapon = candidate.Kind == UpgradeKind.Weapon && candidate.CurrentLevel == 0;
                if (isNewWeapon && !canTakeNewWeapon)
                {
                    continue; // weapon slots are full
                }

                if (WeightOf(candidate.Rarity) > 0)
                {
                    valid.Add(candidate);
                }
            }
        }

        private int PickWeightedIndex()
        {
            int totalWeight = 0;
            for (int i = 0; i < valid.Count; i++)
            {
                totalWeight += WeightOf(valid[i].Rarity);
            }

            // Roll a number in [0, total) and walk the pool until the running weight passes it.
            int roll = random.Next(totalWeight);
            for (int i = 0; i < valid.Count; i++)
            {
                roll -= WeightOf(valid[i].Rarity);
                if (roll < 0)
                {
                    return i;
                }
            }

            return valid.Count - 1; // unreachable when the weights add up; keeps the compiler happy
        }

        private static UpgradeOffer ToOffer(UpgradeCandidate candidate)
        {
            OfferType type;
            if (candidate.Kind == UpgradeKind.Passive)
            {
                type = OfferType.Passive;
            }
            else
            {
                type = candidate.CurrentLevel == 0 ? OfferType.NewWeapon : OfferType.WeaponLevelUp;
            }

            return new UpgradeOffer(type, candidate.Id, candidate.CurrentLevel);
        }
    }
}
