using System;
using System.Collections.Generic;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.UI;
using UnityEngine;

namespace ScrapSwarm.Progression
{
    /// <summary>
    /// XP and level-ups for the current run. Collected scrap feeds XpModel, and each level gained is queued.
    /// The GameFlow sees the queue (HasPendingLevelUp), enters its LevelUp state (which pauses the game) and calls
    /// BeginChoosing: the level-up screen shows cards from UpgradeRoller, and the picked card is applied to the
    /// player's loadout. This class never touches Time.timeScale; the state machine owns pausing.
    /// </summary>
    public class RunProgression : MonoBehaviour
    {
        private const int FallbackCoins = 25;
        private const float FallbackHealFraction = 0.3f;

        [SerializeField] private PlayerLoadout loadout;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private UpgradeCatalog catalog;
        [SerializeField] private LevelUpScreen screen;

        [Tooltip("Free rerolls every run, before the shop's Reroll Chip adds more. The spec gives none.")]
        [SerializeField] private int rerollsPerRun;

        [Tooltip("Seed for the card rolls. 0 = different every run; set a number to reproduce a run while testing.")]
        [SerializeField] private int seed;

        private readonly XpModel xp = new XpModel();
        private readonly List<UpgradeCandidate> candidates = new List<UpgradeCandidate>(16);
        private readonly List<UpgradeOffer> offers = new List<UpgradeOffer>(UpgradeRoller.OptionCount);
        private readonly List<CardContent> cards = new List<CardContent>(UpgradeRoller.OptionCount);
        private readonly Dictionary<string, UpgradeData> passivesById = new Dictionary<string, UpgradeData>();
        private readonly Dictionary<string, WeaponData> weaponsById = new Dictionary<string, WeaponData>();

        private UpgradeRoller roller;
        private int pendingLevelUps;
        private int rerollsLeft;
        private Action onChoicesFinished;

        public int ScrapCollected => xp.TotalCollected;
        public int Level => xp.Level;

        /// <summary>Levels gained that still need a card picked.</summary>
        public bool HasPendingLevelUp => pendingLevelUps > 0;

        /// <summary>Coins from "+25 coins" cards this run. Added to the end-of-run coins in M5.</summary>
        public int BonusCoins { get; private set; }

        private void Awake()
        {
            int actualSeed = seed != 0 ? seed : System.Environment.TickCount;
            roller = new UpgradeRoller(new System.Random(actualSeed));
            rerollsLeft = rerollsPerRun;

            foreach (UpgradeData passive in catalog.passives)
            {
                passivesById.Add(passive.id, passive);
            }

            foreach (WeaponData weapon in catalog.weapons)
            {
                weaponsById.Add(weapon.id, weapon);
            }

            screen.Bind(Pick, Reroll);
        }

        private void OnEnable() => GameEvents.OnScrapCollected += HandleScrapCollected;

        private void OnDisable() => GameEvents.OnScrapCollected -= HandleScrapCollected;

        private void Start()
        {
            RaiseXpChanged(); // so the HUD starts at "Lv 1" with an empty bar
            RaiseRunCoins();
        }

        /// <summary>Extra rerolls for this run (the shop's Reroll Chip). Called at run start.</summary>
        public void AddRerolls(int count)
        {
            rerollsLeft += count;
        }

        private void HandleScrapCollected(int value)
        {
            int levelsGained = xp.Add(value);
            RaiseXpChanged();
            RaiseRunCoins();

            if (levelsGained == 0)
            {
                return;
            }

            for (int i = levelsGained - 1; i >= 0; i--)
            {
                GameEvents.RaiseLevelUp(xp.Level - i);
            }

            // Several levels from one pickup are offered one screen after another.
            pendingLevelUps += levelsGained;
        }

        /// <summary>
        /// Shows the cards for every pending level, one screen after another, then hides the screen and calls
        /// <paramref name="onFinished"/>. Called by the GameFlow's LevelUp state.
        /// </summary>
        public void BeginChoosing(Action onFinished)
        {
            onChoicesFinished = onFinished;
            RollAndShow();
        }

        private void RollAndShow()
        {
            BuildCandidates();
            roller.Roll(candidates, loadout.WeaponCount, offers);

            cards.Clear();
            foreach (UpgradeOffer offer in offers)
            {
                cards.Add(DescribeOffer(offer));
            }

            screen.Show(cards, rerollsLeft);
        }

        private void BuildCandidates()
        {
            candidates.Clear();

            foreach (UpgradeData passive in catalog.passives)
            {
                candidates.Add(new UpgradeCandidate(passive.id, UpgradeKind.Passive, passive.rarity,
                    loadout.GetPassiveLevel(passive), passive.maxLevel));
            }

            foreach (WeaponData weapon in catalog.weapons)
            {
                candidates.Add(new UpgradeCandidate(weapon.id, UpgradeKind.Weapon, weapon.rarity,
                    loadout.GetWeaponLevel(weapon), weapon.MaxLevel));
            }
        }

        private void Pick(int index)
        {
            UpgradeOffer offer = offers[index];
            Apply(offer);

            // With several pending levels, the first screen is for the oldest one: level - pending + 1.
            GameEvents.RaiseUpgradePicked(xp.Level - pendingLevelUps + 1, OfferId(offer));
            pendingLevelUps--;

            if (pendingLevelUps > 0)
            {
                RollAndShow();
                return;
            }

            screen.Hide();
            Action finished = onChoicesFinished;
            onChoicesFinished = null;
            finished?.Invoke();
        }

        private static string OfferId(UpgradeOffer offer)
        {
            switch (offer.Type)
            {
                case OfferType.Coins:
                    return "coins";
                case OfferType.Heal:
                    return "heal";
                default:
                    return offer.Id;
            }
        }

        private void Reroll()
        {
            if (rerollsLeft <= 0)
            {
                return;
            }

            rerollsLeft--;
            RollAndShow();
        }

        private void Apply(UpgradeOffer offer)
        {
            switch (offer.Type)
            {
                case OfferType.Passive:
                    loadout.ApplyPassive(passivesById[offer.Id]);
                    break;
                case OfferType.WeaponLevelUp:
                    loadout.LevelUpWeapon(weaponsById[offer.Id]);
                    break;
                case OfferType.NewWeapon:
                    loadout.AddWeapon(weaponsById[offer.Id]);
                    break;
                case OfferType.Coins:
                    BonusCoins += FallbackCoins;
                    RaiseRunCoins();
                    break;
                case OfferType.Heal:
                    playerHealth.Heal(playerHealth.Max * FallbackHealFraction);
                    break;
            }
        }

        // String building here is fine: it happens a few times per level-up, never per frame.
        private CardContent DescribeOffer(UpgradeOffer offer)
        {
            switch (offer.Type)
            {
                case OfferType.Passive:
                {
                    UpgradeData passive = passivesById[offer.Id];
                    return new CardContent(passive.displayName, LevelText(offer), passive.description,
                        passive.icon, RarityColors.Of(passive.rarity));
                }
                case OfferType.WeaponLevelUp:
                case OfferType.NewWeapon:
                {
                    WeaponData weapon = weaponsById[offer.Id];
                    string levelText = offer.Type == OfferType.NewWeapon ? "New weapon" : LevelText(offer);
                    return new CardContent(weapon.displayName, levelText, weapon.description,
                        weapon.icon, RarityColors.Of(weapon.rarity));
                }
                case OfferType.Coins:
                    return new CardContent("Salvage Cache", "+" + FallbackCoins + " coins",
                        "Bank " + FallbackCoins + " extra coins at the end of the run.", catalog.coinsIcon, RarityColors.Of(Rarity.Common));
                default:
                    return new CardContent("Field Repair", "Heal 30 %",
                        "Restore 30 % of your max HP.", catalog.healIcon, RarityColors.Of(Rarity.Common));
            }
        }

        // ">" rather than an arrow: the Kenney fonts have no arrow glyph (U+2192), and TMP would show a blank instead.
        private static string LevelText(UpgradeOffer offer)
        {
            return offer.FromLevel == 0 ? "New" : "Lv " + offer.FromLevel + " > " + (offer.FromLevel + 1);
        }

        private void RaiseRunCoins()
        {
            GameEvents.RaiseRunCoinsChanged(RunRewards.CoinsEarned(xp.TotalCollected, false, BonusCoins));
        }

        private void RaiseXpChanged()
        {
            GameEvents.RaiseXpChanged(xp.Xp, xp.XpToNextLevel, xp.Level);
        }
    }
}
