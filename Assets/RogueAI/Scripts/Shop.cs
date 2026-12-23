using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace RogueAI
{
    /// <summary>
    /// What the player can buy with real money, through the App Store (Unity IAP).
    ///
    /// Bought once and kept for good (restored by Restore Purchases):
    ///   - Ad-Free Pass (store ID ...removeads): no ads; every ad reward is free. The player still
    ///     taps for each reward and boosts still run on their timers; only the ad is skipped.
    ///   - Double Scrap: twice the scrap from everything the player earns, for good.
    ///   - Starter Pack (1.0): Double Scrap and a pile of scrap, offered after the first Evolve.
    ///   - Three evolution offers: a one-time pack shown at the moment the robot becomes a
    ///     Hacked Vacuum, a Quadruped and a Humanoid, and kept in the shop for a day.
    /// Bought as often as wanted:
    ///   - Three packs of memory cores.
    ///   - The Scrap Vault: it fills with a share of what is banked, and one purchase opens it.
    /// The three scrap packs from 1.0 are built but have no store ID, so they are never listed.
    ///
    /// Every new product has a switch in the balance file ("shop"): switched off, it is not
    /// asked of the store and never shown. Prices come from the store, never from here. A
    /// product is only handed over when the store says it was paid for; what is owned is read
    /// back from the store at every launch and by Restore. In the editor there is no store,
    /// so buying applies at once.
    /// </summary>
    public class Shop : MonoBehaviour
    {
        public static Shop Instance { get; private set; }

        public const int NoAdsPass = 0, Double = 1, Starter = 2, PackSmall = 3, PackMedium = 4, PackLarge = 5,
            CoresSmall = 6, CoresMedium = 7, CoresLarge = 8, OfferHacked = 9, OfferQuadruped = 10, OfferHumanoid = 11, Vault = 12;
        public const int ProductCount = 13;
        const int OfferCount = 3;

        /// <summary>The product IDs as created in App Store Connect. null: not on sale.</summary>
        static readonly string[] StoreIds =
        {
            "com.bullgrinder.rogueai.removeads",
            "com.bullgrinder.rogueai.doublescrap",
            "com.bullgrinder.rogueai.starterpack",
            null, null, null,
            "com.bullgrinder.rogueai.cores_small",
            "com.bullgrinder.rogueai.cores_medium",
            "com.bullgrinder.rogueai.cores_large",
            "com.bullgrinder.rogueai.offer_hackedvacuum",
            "com.bullgrinder.rogueai.offer_quadruped",
            "com.bullgrinder.rogueai.offer_humanoid",
            "com.bullgrinder.rogueai.vault",
        };

        // ---- Tuning ----
        static readonly string[] Names =
        {
            "AD-FREE PASS", "DOUBLE SCRAP", "STARTER PACK", "SCRAP CRATE", "SCRAP CONTAINER", "SCRAP FREIGHTER",
            "CORE CHIP", "CORE STACK", "CORE BANK", "HACKED VACUUM PACK", "QUADRUPED PACK", "HUMANOID PACK", "SCRAP VAULT"
        };
        /// <summary>Scrap in each product, as a share of the next goal's price. 0 means none.</summary>
        static readonly float[] ScrapShare = { 0f, 0f, 0.3f, 0.2f, 0.6f, 1.5f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
        const int MinPack = 200;
        /// <summary>An evolution offer stays in the shop this long after it was first shown.</summary>
        const double OfferSeconds = 24 * 3600;
        /// <summary>The vault can be opened once it holds this share of what it can.</summary>
        const float VaultOpensAt = 0.2f;

        const string NoAdsKey = "rogueai.noads", DoubleKey = "rogueai.double", StarterKey = "rogueai.starter";
        const string OfferKey = "rogueai.offer.";   // + 0..2: 1 once bought on this device (never cleared: its cores are given once)
        const string OfferUntilKey = "rogueai.offer.until."; // + 0..2: unix seconds the offer leaves the shop
        const string VaultKey = "rogueai.vault";

        public bool NoAds { get; private set; }
        public bool DoubleScrap { get; private set; }
        bool starterBought;
        readonly bool[] offerBought = new bool[OfferCount];

        /// <summary>True while the shop covers the screen.</summary>
        public bool Open;

        /// <summary>True while a purchase or a restore is with the store.</summary>
        public bool Busy { get; private set; }

        /// <summary>The evolution offer on screen as a card of its own, or -1.</summary>
        public int OfferUp { get; private set; } = -1;

        /// <summary>What Double Scrap adds to the scrap multiplier: 1 when owned. It adds to the ad boost, never multiplies it.</summary>
        public float Bonus => DoubleScrap ? 1f : 0f;

        /// <summary>
        /// What Double Scrap does to scrap that is not banked at the dock (drone scrap, crates,
        /// missions, Frenzy rewards, boss prizes, gifts): 2 when owned, else 1. At the dock it
        /// is part of the live multiplier instead, where it adds to the ad boost.
        /// </summary>
        public static float DoubleFactor => Instance != null && Instance.DoubleScrap ? 2f : 1f;

        StoreController store;
        readonly string[] prices = new string[ProductCount];
        bool restoring;
        bool fetchRetried;

        void Awake()
        {
            Instance = this;
            NoAds = PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
            DoubleScrap = PlayerPrefs.GetInt(DoubleKey, 0) == 1;
            starterBought = PlayerPrefs.GetInt(StarterKey, 0) == 1;
            for (int i = 0; i < OfferCount; i++) offerBought[i] = PlayerPrefs.GetInt(OfferKey + i, 0) == 1;
        }

        /// <summary>
        /// No real store: buying applies at once, for free, and prices read TEST. In the editor,
        /// and in the Android test APK, which is installed by hand and has no Google Play listing
        /// behind it. Never in a build that goes to a store (see AndroidBuild).
        /// </summary>
        static bool FreeTest
        {
            get
            {
#if UNITY_ANDROID && ROBOVORE_FREE_SHOP && !ROBOVORE_STORE
                return true;
#else
                return Application.isEditor;
#endif
            }
        }

        void Start()
        {
            if (!FreeTest) Connect();
        }

        void OnDestroy()
        {
            if (store == null) return;
            store.OnProductsFetched -= ProductsFetched;
            store.OnProductsFetchFailed -= ProductsFetchFailed;
            store.OnPurchasesFetched -= PurchasesFetched;
            store.OnPurchasePending -= PurchasePending;
            store.OnPurchaseFailed -= PurchaseFailed;
            store.OnPurchaseDeferred -= PurchaseDeferred;
        }

        // ---------- The store ----------

        public static bool IsOffer(int product) => product >= OfferHacked && product <= OfferHumanoid;
        public static bool IsCores(int product) => product >= CoresSmall && product <= CoresLarge;

        /// <summary>Bought again and again: scrap packs, core packs and the vault. The rest is owned once.</summary>
        static bool Consumable(int product) => (product >= PackSmall && product <= PackLarge) || IsCores(product) || product == Vault;

        /// <summary>The switch for a product in the balance file. The two 1.0 products have none.</summary>
        static bool SwitchedOn(int product)
        {
            Balance.ShopConfig cfg = Balance.Data.shop;
            switch (product)
            {
                case Double: return cfg.doubleScrap;
                case CoresSmall: return cfg.coresSmall;
                case CoresMedium: return cfg.coresMedium;
                case CoresLarge: return cfg.coresLarge;
                case OfferHacked: return cfg.offerHackedVacuum;
                case OfferQuadruped: return cfg.offerQuadruped;
                case OfferHumanoid: return cfg.offerHumanoid;
                case Vault: return cfg.vault;
                default: return true;
            }
        }

        /// <summary>Fails quietly: without a store the shop just shows no prices.</summary>
        async void Connect()
        {
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnProductsFetched += ProductsFetched;
                store.OnProductsFetchFailed += ProductsFetchFailed;
                store.OnPurchasesFetched += PurchasesFetched;
                store.OnPurchasePending += PurchasePending;
                store.OnPurchaseFailed += PurchaseFailed;
                store.OnPurchaseDeferred += PurchaseDeferred;

                await store.Connect();
                Fetch(false);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Store did not connect: " + e.Message);
            }
        }

        /// <summary>Asks the store for every product on sale, or only for the two that 1.0 sells.</summary>
        void Fetch(bool firstVersionOnly)
        {
            var wanted = new List<ProductDefinition>();
            for (int i = 0; i < ProductCount; i++)
            {
                if (!Listed(i)) continue;
                if (firstVersionOnly && i != NoAdsPass && i != Starter) continue;
                wanted.Add(new ProductDefinition(StoreIds[i], Consumable(i) ? ProductType.Consumable : ProductType.NonConsumable));
            }
            store.FetchProducts(wanted);
        }

        void ProductsFetched(List<Product> products)
        {
            foreach (Product p in products)
            {
                int i = Index(p);
                if (i >= 0) prices[i] = p.metadata.localizedPriceString;
            }
            // What was bought before, on this phone or another one with the same Apple account.
            store.FetchPurchases();
        }

        /// <summary>
        /// A product the store does not know (not created yet, or not approved) must not take the
        /// others down with it: if nothing at all came back, ask once more for the 1.0 products alone.
        /// </summary>
        void ProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning("Store: " + failure.FailedFetchProducts.Count + " products not fetched: " + failure.FailureReason);
            if (fetchRetried || !string.IsNullOrEmpty(prices[NoAdsPass])) return;
            fetchRetried = true;
            try { Fetch(true); }
            catch (System.Exception e) { Debug.LogWarning("Store: second fetch failed: " + e.Message); }
        }

        void PurchasesFetched(Orders orders)
        {
            foreach (ConfirmedOrder order in orders.ConfirmedOrders) Grant(order, false);
        }

        /// <summary>Paid for: hand it over, then tell the store it arrived.</summary>
        void PurchasePending(PendingOrder order)
        {
            Grant(order, true);
            foreach (CartItem item in order.CartOrdered.Items())
                if (Index(item.Product) >= 0) Telemetry.PurchaseCompleted(item.Product.definition.id);
            store.ConfirmPurchase(order);
            Busy = false;
        }

        void PurchaseFailed(FailedOrder order)
        {
            Busy = false;
            if (order.FailureReason != PurchaseFailureReason.UserCancelled) Hud.Log("Purchase not completed.");
        }

        /// <summary>Waiting for someone else's approval (Ask to Buy): it arrives later as a paid order.</summary>
        void PurchaseDeferred(DeferredOrder order)
        {
            Busy = false;
            Hud.Log("Purchase waiting for approval.");
        }

        void Grant(Order order, bool paidNow)
        {
            foreach (CartItem item in order.CartOrdered.Items())
            {
                int i = Index(item.Product);
                // Cores and the vault are handed over when they are paid for, never from the list of past orders.
                if (i >= 0 && (paidNow || !Consumable(i))) Apply(i, paidNow);
            }
        }

        static int Index(Product product)
        {
            if (product == null) return -1;
            return System.Array.IndexOf(StoreIds, product.definition.id);
        }

        // ---------- What the HUD asks ----------

        /// <summary>False for a product that is not sold in this version, or is switched off.</summary>
        public bool Listed(int product) => StoreIds[product] != null && SwitchedOn(product);

        public string Name(int product) => Names[product];

        /// <summary>The store's own price text, or "" while the store has not answered.</summary>
        public string Price(int product)
        {
            if (FreeTest) return "TEST";
            return prices[product] ?? "";
        }

        /// <summary>One minute of unboosted play at the robot's present form, in scrap: what a supply crate holds.</summary>
        static float MinuteOfPlay
        {
            get
            {
                PlayerStats stats = PlayerStats.Instance;
                return stats != null ? SupplyDrop.PadShare * stats.FullCargoValue : 0f;
            }
        }

        /// <summary>Minutes of unboosted play an evolution offer's scrap is worth: more for each later form.</summary>
        public static float OfferMinutes(int product)
        {
            float[] minutes = Balance.Data.shop.offerScrapMinutes;
            if (!IsOffer(product) || minutes == null || minutes.Length == 0) return 0f;
            return minutes[Mathf.Min(product - OfferHacked, minutes.Length - 1)];
        }

        public int Scrap(int product)
        {
            if (IsOffer(product)) return Mathf.Max(MinPack, Mathf.RoundToInt(MinuteOfPlay * OfferMinutes(product)));
            if (product == Vault) return VaultScrap;
            if (ScrapShare[product] <= 0f) return 0;
            PlayerStats stats = PlayerStats.Instance;
            int goal = stats != null ? stats.GoalPrice : 0;
            return Mathf.Max(MinPack, Mathf.RoundToInt(goal * ScrapShare[product]));
        }

        /// <summary>Memory cores in a product, or 0.</summary>
        public int Cores(int product)
        {
            Balance.ShopConfig cfg = Balance.Data.shop;
            if (IsCores(product)) return At(cfg.coresInPack, product - CoresSmall);
            if (IsOffer(product)) return At(cfg.offerCores, product - OfferHacked);
            return 0;
        }

        static int At(int[] values, int i) => values != null && values.Length > 0 ? values[Mathf.Min(i, values.Length - 1)] : 0;

        public string Detail(int product)
        {
            switch (product)
            {
                case NoAdsPass: return "No ads. Every ad reward free.";
                case Double: return Strings.Get("shop.double.detail");
                case Starter: return Strings.Format("shop.starter.detail", Hud.Short(Scrap(product)));
                case Vault: return "Fills as you bank. Open it to take the lot.";
            }
            if (IsCores(product)) return "+" + Cores(product) + " memory cores";
            if (IsOffer(product)) return "+" + Hud.Short(Scrap(product)) + " scrap, golden crate, +" + Cores(product) + " cores";
            return "+" + Hud.Short(Scrap(product)) + " scrap, right now";
        }

        /// <summary>False for a product that is owned already or not on offer (yet, or any more).</summary>
        public bool Available(int product)
        {
            if (!Listed(product)) return false;
            switch (product)
            {
                case NoAdsPass: return !NoAds;
                case Double: return !DoubleScrap;
                // Once, after the first Evolve, and only while it is still a bargain.
                case Starter: return !starterBought && !DoubleScrap && PlayerStats.Instance != null && PlayerStats.Instance.Form >= 1;
                case Vault: return VaultScrap > 0 && VaultScrap >= VaultCapacity * VaultOpensAt;
            }
            if (IsOffer(product)) return !offerBought[product - OfferHacked] && OfferSecondsLeft(product) > 0;
            return true;
        }

        // ---------- Evolution offers ----------

        static double Now => (System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;

        /// <summary>Seconds an evolution offer still has in the shop. 0: never shown, or run out.</summary>
        public double OfferSecondsLeft(int product)
        {
            double until;
            if (!IsOffer(product) || !double.TryParse(PlayerPrefs.GetString(OfferUntilKey + (product - OfferHacked), ""), out until)) return 0;
            return System.Math.Max(0, until - Now);
        }

        /// <summary>
        /// The robot has just evolved into a form. Reaching the Hacked Vacuum, the Quadruped and
        /// the Humanoid each open a one-time offer: a card now, then a day in the shop.
        /// </summary>
        public void Evolved(int form)
        {
            int k = form - 1;
            if (k < 0 || k >= OfferCount) return;
            int product = OfferHacked + k;
            if (!Listed(product) || offerBought[k] || PlayerPrefs.HasKey(OfferUntilKey + k)) return;
            PlayerPrefs.SetString(OfferUntilKey + k, ((long)(Now + OfferSeconds)).ToString());
            PlayerPrefs.Save();
            OfferUp = product;
            Telemetry.OfferShown(StoreIds[product], form);
        }

        public void CloseOffer()
        {
            OfferUp = -1;
        }

        // ---------- The Scrap Vault ----------

        public int VaultScrap => PlayerPrefs.GetInt(VaultKey, 0);

        /// <summary>What the vault holds when full: so many minutes of unboosted play at the robot's present form.</summary>
        public int VaultCapacity => Mathf.Max(MinPack, Mathf.RoundToInt(MinuteOfPlay * Balance.Data.shop.vaultMinutes));

        public bool VaultFull => VaultScrap >= VaultCapacity;

        /// <summary>A load has been banked: a share of its plain value goes into the vault as well, until it is full.</summary>
        public void FillVault(int banked)
        {
            if (!Listed(Vault) || banked <= 0) return;
            int capacity = VaultCapacity;
            int held = VaultScrap;
            if (held >= capacity) return;
            PlayerPrefs.SetInt(VaultKey, Mathf.Min(capacity, held + Mathf.Max(1, Mathf.RoundToInt(banked * Balance.Data.shop.vaultShare))));
        }

        // ---------- Buying ----------

        /// <summary>Starts the purchase. The product arrives when the store confirms the payment.</summary>
        public void Buy(int product)
        {
            if (Busy || !Available(product)) return;

            if (FreeTest)
            {
                Apply(product, true);
                return;
            }

            Product item = store != null ? store.GetProductById(StoreIds[product]) : null;
            if (item == null)
            {
                Hud.Log("The store is not available right now.");
                return;
            }
            Busy = true;
            Telemetry.PurchaseStarted(StoreIds[product]);
            store.PurchaseProduct(item);
        }

        /// <summary>How many of the things that are bought once this device knows it owns.</summary>
        int OwnedCount()
        {
            int n = (NoAds ? 1 : 0) + (DoubleScrap ? 1 : 0) + (starterBought ? 1 : 0);
            for (int i = 0; i < OfferCount; i++)
                if (offerBought[i]) n++;
            return n;
        }

        /// <summary>Gets back what was bought before with this Apple account: the Ad-Free Pass, Double Scrap, the Starter Pack and the one-time offers.</summary>
        public void Restore()
        {
            if (Busy || restoring) return;
            if (store == null)
            {
                Hud.Log(FreeTest ? "Nothing to restore in a test build." : "The store is not available right now.");
                return;
            }

            restoring = true;
            int had = OwnedCount();
            store.RestoreTransactions((ok, error) =>
            {
                restoring = false;
                if (!ok)
                {
                    Hud.Log("Could not reach the store. Try again later.");
                    return;
                }
                store.FetchPurchases();
                StartCoroutine(ReportRestore(had));
            });
        }

        System.Collections.IEnumerator ReportRestore(int had)
        {
            yield return new WaitForSecondsRealtime(1.5f); // let the store's answer arrive
            int now = OwnedCount();
            Hud.Log(now == 0 ? "Nothing to restore." : (now > had ? "Purchases restored." : "Purchases are up to date."));
        }

        /// <summary>
        /// Hands a product over. Safe to call again for something owned: the store reports
        /// every owned product at each launch, and what comes with it is given once.
        /// </summary>
        void Apply(int product, bool announce)
        {
            bool fresh;
            if (product == NoAdsPass) fresh = !NoAds;
            else if (product == Double) fresh = !DoubleScrap;
            else if (product == Starter) fresh = !starterBought;
            else if (IsOffer(product)) fresh = !offerBought[product - OfferHacked];
            else fresh = true; // bought again and again

            if (fresh)
            {
                // What comes with it, sized before anything changes hands.
                int scrap = Scrap(product);
                int cores = Cores(product);
                if (product == Vault)
                {
                    PlayerPrefs.SetInt(VaultKey, 0);
                    Telemetry.VaultOpened(scrap);
                }
                if (scrap > 0 && Wallet.Instance != null) Wallet.Instance.Add(scrap);
                if (cores > 0) Memory.Earn(cores, IsOffer(product) ? "offer" : "purchase", false);
                if (IsOffer(product))
                {
                    SupplyDrop.GrantGolden(SupplyDrop.PadShare);
                    Telemetry.OfferBought(StoreIds[product], PlayerStats.Instance != null ? PlayerStats.Instance.Form : 0);
                    if (OfferUp == product) OfferUp = -1;
                }
            }

            if (product == NoAdsPass) NoAds = true;
            if (product == Double || product == Starter) DoubleScrap = true;
            if (product == Starter) starterBought = true;
            if (IsOffer(product)) offerBought[product - OfferHacked] = true;
            Save();

            if (fresh && announce)
            {
                Sfx.Play(Sfx.Id.Buy);
                Haptics.Success();
                Hud.Log("Purchased: " + Names[product] + ".");
            }
        }

        /// <summary>
        /// For ERASE PROGRESS: forgets the Ad-Free Pass, Double Scrap and the Starter Pack on this
        /// device (the store gives them back at the next launch, or by Restore) and empties the
        /// vault. The evolution offers stay as they are: their cores are permanent and given once.
        /// </summary>
        public void ResetAll()
        {
            NoAds = DoubleScrap = starterBought = false;
            PlayerPrefs.SetInt(VaultKey, 0);
            Save();
        }

        void Save()
        {
            PlayerPrefs.SetInt(NoAdsKey, NoAds ? 1 : 0);
            PlayerPrefs.SetInt(DoubleKey, DoubleScrap ? 1 : 0);
            PlayerPrefs.SetInt(StarterKey, starterBought ? 1 : 0);
            for (int i = 0; i < OfferCount; i++)
                if (offerBought[i]) PlayerPrefs.SetInt(OfferKey + i, 1);
            PlayerPrefs.Save();
        }
    }
}
