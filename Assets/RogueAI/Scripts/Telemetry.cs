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
    /// Nothing is sent from the editor, so test runs do not pollute the numbers. Nothing
    /// is sent before the launch consent step either, and where the consent form applies
    /// only if the player agreed (see Privacy). The player can turn it off in Settings. Each event name and its parameters must also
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

        /// <summary>What the launch consent step decided (see Privacy). Nothing starts before it has.</summary>
        static bool allowed;
        static bool starting;

        /// <summary>
        /// Called by Privacy when the launch questions are over, and again if the player
        /// changes their answer. The service is only started once analytics is allowed.
        /// Fails quietly: the game never waits on it.
        /// </summary>
        public static async void SetAllowed(bool value)
        {
            allowed = value;
            if (Application.isEditor) return;

            if (allowed && !starting && UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                starting = true;
                try
                {
                    await UnityServices.InitializeAsync();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Analytics did not start: " + e.Message);
                }
                starting = false;
            }
            ApplyConsent();
        }

        static void ApplyConsent()
        {
            if (!Live) return;
            try
            {
                ConsentState state = EndUserConsent.GetConsentState();
                state.AnalyticsIntent = Enabled && allowed ? ConsentStatus.Granted : ConsentStatus.Denied;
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
            if (!Live || !Enabled || !allowed) return;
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
