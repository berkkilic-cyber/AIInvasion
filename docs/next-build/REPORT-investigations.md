# Investigations (report only, nothing changed)

## 1. $40 of IAP revenue in Unity Analytics on 4 December, nothing in App Store Connect

**Very likely TestFlight or Xcode purchases.** From the code:

- `Telemetry.cs` starts Unity Services with `UnityServices.InitializeAsync()` and no options. That puts every install in the **production** environment: App Store, TestFlight and Xcode builds alike.
- The Unity IAP package (5.6.0) reports each completed purchase to Analytics by itself as a revenue transaction. It does not know a sandbox purchase from a real one: StoreKit's sandbox returns a normal-looking success with the product's real price.
- A TestFlight purchase costs nothing and never reaches App Store Connect's proceeds. So revenue in Unity with nothing at Apple is exactly what test purchases look like.

I cannot see either dashboard, so I have not confirmed that the 4 December events came from a test device. To confirm: in Unity Analytics, open the transaction events for that day and look at the user IDs or the app version/build; a build number that is not the App Store's one settles it.

**Proposed fix** (small, not applied): the project already has a native check, `RobovoreIsSandbox()`, that is 1 for Xcode and TestFlight installs and 0 for App Store installs (it reads the receipt's name). Use it when Unity Services starts:

- sandbox or debug build: `InitializeAsync(new InitializationOptions().SetEnvironmentName("development"))`
- App Store build: as now (production)

You would create a "development" environment in the Unity dashboard once. Test devices then stop counting in production: events, revenue and all. The 4 December figure itself cannot be removed from the dashboard, only filtered.

## 2. App Tracking Transparency

- **Shown: yes.** `Privacy.Begin()` calls Apple's prompt through `RobovoreNative.mm` on the first launch, right after the loading screen, before Google's consent form (which only appears in the EEA, UK and Switzerland). iOS shows it once per install.
- **Share who accept: not known, and not recorded.** No analytics event stores the answer, so neither I nor the dashboard can say. Apple does not report it either.
- **Proposal** (not applied): send one event, `att_answer` with `status` (authorized, denied, restricted), when the prompt returns. One caveat: where the player has turned play statistics off, or the consent rules stop analytics, the event is not sent, so the share would be of players who allow statistics.

## 3. Double Scrap wording

**It does say "+1x".** `Shop.cs`, lines 306 and 307:

- Double Scrap: "All scrap +1x forever"
- Starter Pack: "All scrap +1x forever  +N scrap"

These are the lines under the product names in the shop. I have not opened the live App Store build to see it on screen, but this is the text in the 1.1 code and nothing overrides it. It breaks the rule in this work order ("Never show additive bonuses as +1x").

**Proposal** (not applied): "Double scrap from everything, forever". It is still true with an ad boost running, because the boost is added to it, not multiplied. Both lines would move into the strings table at the same time.
