using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace RogueAI
{
    /// <summary>
    /// Anonymous play statistics through Unity Analytics, to see how many players come
    /// back (retention) and how far they get. Sessions and new players are counted by
    /// the SDK itself; the events below add where players are in the game.
    ///
    /// Nothing is sent from the editor, so test runs do not pollute the numbers. The
    /// player can turn it off in Settings. Each event name and its parameters must also
    /// be defined in the Unity dashboard (Analytics > Event Manager) or it is discarded.
    /// </summary>
    public static class Telemetry
    {
        const string OffKey = "rogueai.analytics.off";

        /// <summary>The player's choice, kept between runs. On unless turned off.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(OffKey, 0) == 0;
            set
            {
                PlayerPrefs.SetInt(OffKey, value ? 0 : 1);
                PlayerPrefs.Save();
                ApplyConsent();
            }
        }

        static bool Live => !Application.isEditor && UnityServices.State == ServicesInitializationState.Initialized;

        /// <summary>Call once at launch. Fails quietly: the game never waits on it.</summary>
        public static async void Start()
        {
            if (Application.isEditor) return;
            try
            {
                await UnityServices.InitializeAsync();
                ApplyConsent();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Analytics did not start: " + e.Message);
            }
        }

        static void ApplyConsent()
        {
            if (!Live) return;
            try
            {
                ConsentState state = EndUserConsent.GetConsentState();
                state.AnalyticsIntent = Enabled ? ConsentStatus.Granted : ConsentStatus.Denied;
                EndUserConsent.SetConsentState(state);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Analytics consent not applied: " + e.Message);
            }
        }

        // ---------- What the game reports ----------

        public static void UpgradeBought(string stat, int level, int form)
        {
            Send(new CustomEvent("upgradeBought") { { "stat", stat }, { "level", level }, { "form", form } });
        }

        public static void ArmBought(int arms, int form)
        {
            Send(new CustomEvent("armBought") { { "arms", arms }, { "form", form } });
        }

        public static void Evolved(int form, string formName)
        {
            Send(new CustomEvent("evolved") { { "form", form }, { "formName", formName } });
        }

        public static void UnitDestroyed(int form, string room, int carried)
        {
            Send(new CustomEvent("unitDestroyed") { { "form", form }, { "room", room }, { "carried", carried } });
        }

        static void Send(CustomEvent e)
        {
            if (!Live || !Enabled) return;
            try
            {
                AnalyticsService.Instance.RecordEvent(e);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Analytics event dropped: " + ex.Message);
            }
        }
    }
}
