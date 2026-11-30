using UnityEngine;

namespace RogueAI
{
    /// <summary>
    /// What the player can buy with real money. One currency, so three kinds of product:
    ///   - No-ads pass: every ad offer pays out at once, no video.
    ///   - Permanent double: everything banked is worth twice as much, for good.
    ///   - Scrap packs: sized to the player's next goal, so a pack matters at every stage.
    ///   - Starter bundle: the double plus a small pack, offered once after the first Evolve.
    ///
    /// There is no store connection yet. Buying applies the effect at once, so the offers
    /// and their strength can be judged in play; Buy() is where the App Store purchase
    /// goes later. Prices are placeholders too.
    /// </summary>
    public class Shop : MonoBehaviour
    {
        public static Shop Instance { get; private set; }

        public const int NoAdsPass = 0, Double = 1, Starter = 2, PackSmall = 3, PackMedium = 4, PackLarge = 5;
        public const int ProductCount = 6;

        // ---- Tuning ----
        static readonly string[] Names = { "NO ADS", "DOUBLE SCRAP", "STARTER BUNDLE", "SCRAP CRATE", "SCRAP CONTAINER", "SCRAP FREIGHTER" };
        static readonly string[] Prices = { "$5.99", "$4.99", "$2.99", "$1.99", "$4.99", "$9.99" };
        /// <summary>Scrap in each product, as a share of the next goal's price. 0 means none.</summary>
        static readonly float[] ScrapShare = { 0f, 0f, 0.3f, 0.2f, 0.6f, 1.5f };
        const int MinPack = 200;

        const string NoAdsKey = "rogueai.noads", DoubleKey = "rogueai.double", StarterKey = "rogueai.starter";

        public bool NoAds { get; private set; }
        public bool DoubleScrap { get; private set; }
        bool starterBought;

        /// <summary>True while the shop covers the screen.</summary>
        public bool Open;

        /// <summary>What every banked load is multiplied by, on top of any ad boost.</summary>
        public float Multiplier => DoubleScrap ? 2f : 1f;

        void Awake()
        {
            Instance = this;
            NoAds = PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
            DoubleScrap = PlayerPrefs.GetInt(DoubleKey, 0) == 1;
            starterBought = PlayerPrefs.GetInt(StarterKey, 0) == 1;
        }

        public string Name(int product) => Names[product];
        public string Price(int product) => Prices[product];

        public int Scrap(int product)
        {
            if (ScrapShare[product] <= 0f) return 0;
            PlayerStats stats = PlayerStats.Instance;
            int goal = stats != null ? stats.GoalPrice : 0;
            return Mathf.Max(MinPack, Mathf.RoundToInt(goal * ScrapShare[product]));
        }

        public string Detail(int product)
        {
            switch (product)
            {
                case NoAdsPass: return "Every ad reward at once, no video";
                case Double: return "Everything you bank is worth x2, forever";
                case Starter: return "Double scrap forever  +" + Hud.Short(Scrap(product)) + " scrap";
                default: return "+" + Hud.Short(Scrap(product)) + " scrap, right now";
            }
        }

        /// <summary>False for a product that is owned already or not on offer yet.</summary>
        public bool Available(int product)
        {
            switch (product)
            {
                case NoAdsPass: return !NoAds;
                case Double: return !DoubleScrap;
                // Once, after the first Evolve, and only while it is still a bargain.
                case Starter: return !starterBought && !DoubleScrap && PlayerStats.Instance != null && PlayerStats.Instance.Form >= 1;
                default: return true;
            }
        }

        /// <summary>Placeholder purchase: applies the product straight away.</summary>
        public void Buy(int product)
        {
            if (!Available(product)) return;

            int scrap = Scrap(product);
            if (product == NoAdsPass) NoAds = true;
            if (product == Double || product == Starter) DoubleScrap = true;
            if (product == Starter) starterBought = true;
            if (scrap > 0 && Wallet.Instance != null) Wallet.Instance.Add(scrap);
            Save();

            Hud.Log("Purchased: " + Names[product] + ".");
        }

        /// <summary>For the test RESET button: forgets every purchase.</summary>
        public void ResetAll()
        {
            NoAds = DoubleScrap = starterBought = false;
            Save();
        }

        void Save()
        {
            PlayerPrefs.SetInt(NoAdsKey, NoAds ? 1 : 0);
            PlayerPrefs.SetInt(DoubleKey, DoubleScrap ? 1 : 0);
            PlayerPrefs.SetInt(StarterKey, starterBought ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
