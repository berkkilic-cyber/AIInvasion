using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace RogueAI
{
    /// <summary>
    /// What the player can buy with real money, through the App Store (Unity IAP).
    /// Version 1 sells two things, both bought once and kept for good:
    ///   - Remove Ads: every ad offer pays out at once, no video.
    ///   - Starter Pack: everything banked is worth double, plus a pile of scrap. Offered
    ///     once, after the first Evolve.
    /// Double Scrap on its own and the three scrap packs are built but not on sale: they
    /// have no store ID, so they are never listed. Give one an ID to switch it on.
    ///
    /// Prices come from the store, never from here. A product is only handed over when
    /// the store says it was paid for; what is owned is read back from the store at every
    /// launch and by Restore. In the editor there is no store, so buying applies at once.
    /// </summary>
    public class Shop : MonoBehaviour
    {
        public static Shop Instance { get; private set; }

        public const int NoAdsPass = 0, Double = 1, Starter = 2, PackSmall = 3, PackMedium = 4, PackLarge = 5;
        public const int ProductCount = 6;

        /// <summary>The product IDs as created in App Store Connect. null: not on sale.</summary>
        static readonly string[] StoreIds =
        {
            "com.bullgrinder.rogueai.removeads",
            null,
            "com.bullgrinder.rogueai.starterpack",
            null, null, null,
        };

        // ---- Tuning ----
        static readonly string[] Names = { "REMOVE ADS", "DOUBLE SCRAP", "STARTER PACK", "SCRAP CRATE", "SCRAP CONTAINER", "SCRAP FREIGHTER" };
        /// <summary>Scrap in each product, as a share of the next goal's price. 0 means none.</summary>
        static readonly float[] ScrapShare = { 0f, 0f, 0.3f, 0.2f, 0.6f, 1.5f };
        const int MinPack = 200;

        const string NoAdsKey = "rogueai.noads", DoubleKey = "rogueai.double", StarterKey = "rogueai.starter";

        public bool NoAds { get; private set; }
        public bool DoubleScrap { get; private set; }
        bool starterBought;

        /// <summary>True while the shop covers the screen.</summary>
        public bool Open;

        /// <summary>True while a purchase or a restore is with the store.</summary>
        public bool Busy { get; private set; }

        /// <summary>What Double Scrap adds to the scrap multiplier: 1 when owned. It adds to the ad boost, never multiplies it.</summary>
        public float Bonus => DoubleScrap ? 1f : 0f;

        StoreController store;
        readonly string[] prices = new string[ProductCount];
        bool restoring;

        void Awake()
        {
            Instance = this;
            NoAds = PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
            DoubleScrap = PlayerPrefs.GetInt(DoubleKey, 0) == 1;
            starterBought = PlayerPrefs.GetInt(StarterKey, 0) == 1;
        }

        void Start()
        {
            if (!Application.isEditor) Connect();
        }

        void OnDestroy()
        {
            if (store == null) return;
            store.OnProductsFetched -= ProductsFetched;
            store.OnPurchasesFetched -= PurchasesFetched;
            store.OnPurchasePending -= PurchasePending;
            store.OnPurchaseFailed -= PurchaseFailed;
            store.OnPurchaseDeferred -= PurchaseDeferred;
        }

        // ---------- The store ----------

        /// <summary>Fails quietly: without a store the shop just shows no prices.</summary>
        async void Connect()
        {
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnProductsFetched += ProductsFetched;
                store.OnPurchasesFetched += PurchasesFetched;
                store.OnPurchasePending += PurchasePending;
                store.OnPurchaseFailed += PurchaseFailed;
                store.OnPurchaseDeferred += PurchaseDeferred;

                await store.Connect();

                var wanted = new List<ProductDefinition>();
                for (int i = 0; i < ProductCount; i++)
                    if (StoreIds[i] != null)
                        wanted.Add(new ProductDefinition(StoreIds[i], ScrapShare[i] > 0f && i != Starter ? ProductType.Consumable : ProductType.NonConsumable));
                store.FetchProducts(wanted);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Store did not connect: " + e.Message);
            }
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

        void Grant(Order order, bool announce)
        {
            foreach (CartItem item in order.CartOrdered.Items())
            {
                int i = Index(item.Product);
                if (i >= 0) Apply(i, announce);
            }
        }

        static int Index(Product product)
        {
            if (product == null) return -1;
            return System.Array.IndexOf(StoreIds, product.definition.id);
        }

        // ---------- What the HUD asks ----------

        /// <summary>False for a product that is not sold in this version.</summary>
        public bool Listed(int product) => StoreIds[product] != null;

        public string Name(int product) => Names[product];

        /// <summary>The store's own price text, or "" while the store has not answered.</summary>
        public string Price(int product)
        {
            if (Application.isEditor) return "TEST";
            return prices[product] ?? "";
        }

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
                case Double: return "Scrap x1 > x2 forever, before boosts";
                case Starter: return "Scrap x1 > x2 forever  +" + Hud.Short(Scrap(product)) + " scrap";
                default: return "+" + Hud.Short(Scrap(product)) + " scrap, right now";
            }
        }

        /// <summary>False for a product that is owned already or not on offer yet.</summary>
        public bool Available(int product)
        {
            if (!Listed(product)) return false;
            switch (product)
            {
                case NoAdsPass: return !NoAds;
                case Double: return !DoubleScrap;
                // Once, after the first Evolve, and only while it is still a bargain.
                case Starter: return !starterBought && !DoubleScrap && PlayerStats.Instance != null && PlayerStats.Instance.Form >= 1;
                default: return true;
            }
        }

        /// <summary>Starts the purchase. The product arrives when the store confirms the payment.</summary>
        public void Buy(int product)
        {
            if (Busy || !Available(product)) return;

            if (Application.isEditor)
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

        /// <summary>Gets back what was bought before with this Apple account.</summary>
        public void Restore()
        {
            if (Busy || restoring) return;
            if (store == null)
            {
                Hud.Log(Application.isEditor ? "Restore needs a phone." : "The store is not available right now.");
                return;
            }

            restoring = true;
            bool had = NoAds || starterBought;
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

        System.Collections.IEnumerator ReportRestore(bool had)
        {
            yield return new WaitForSecondsRealtime(1.5f); // let the store's answer arrive
            Hud.Log(NoAds || starterBought ? (had ? "Purchases are up to date." : "Purchases restored.") : "Nothing to restore.");
        }

        /// <summary>
        /// Hands a product over. Safe to call again for something owned: the store reports
        /// every owned product at each launch, and the scrap in the pack is given once.
        /// </summary>
        void Apply(int product, bool announce)
        {
            bool fresh = product == NoAdsPass ? !NoAds : (product == Double ? !DoubleScrap : (product != Starter || !starterBought));

            int scrap = fresh ? Scrap(product) : 0;
            if (product == NoAdsPass) NoAds = true;
            if (product == Double || product == Starter) DoubleScrap = true;
            if (product == Starter) starterBought = true;
            if (scrap > 0 && Wallet.Instance != null) Wallet.Instance.Add(scrap);
            Save();

            if (fresh && announce)
            {
                Sfx.Play(Sfx.Id.Buy);
                Haptics.Success();
                Hud.Log("Purchased: " + Names[product] + ".");
            }
        }

        /// <summary>For the test ERASE button: forgets every purchase on this device.</summary>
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
