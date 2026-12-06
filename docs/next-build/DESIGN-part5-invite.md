# Part 5: invite a friend. Design note (nothing built yet, waiting for your OK)

## 1. Verifying an invite without our own server

**Unity Gaming Services: anonymous Authentication + Cloud Code + Cloud Save.** The game already starts Unity Services for Analytics, so this adds two packages (`com.unity.services.authentication`, `com.unity.services.cloudcode`; Cloud Save is used from Cloud Code only), not a new vendor.

- On first launch with a connection the game signs in anonymously. Unity gives the install a player ID, kept in the Keychain.
- **The code** is made by a Cloud Code function, not by the phone: 6 characters from a 31-letter alphabet (no 0/O, 1/I/L), stored in Cloud Save as `code -> player ID` and `player ID -> code`. The function retries on a collision.
- **Entering a code** calls a function `redeem(code)`. The server checks: the code exists; it is not the caller's own; the caller has not redeemed one before; the caller's account is under 24 hours old (server time, not the phone's clock). It then records "this player was invited by X, reward pending".
- **The milestone**: when the invited player reaches the first evolution the game calls `milestone()`. The server marks the invite complete, returns "5 cores for you", and adds 1 to the inviter's "unclaimed" count if the inviter is under the cap of 5.
- **The inviter** calls `claim()` on each launch. The server returns how many invites completed since last time and zeroes the count; the game grants 5 cores each and shows the popup.
- Only Cloud Code can write these records (Cloud Save access set to server-only), so an edited phone cannot grant itself anything.
- **Offline**: every call is queued in the save and retried at the next launch with a connection. Nothing is shown as an error; the code field just says "will be checked when you are online". Rewards arrive when the call gets through.

**Cost at our scale**: Authentication is free. Cloud Code's free tier is 100 GB-seconds a month and Cloud Save's is 5 GB of storage; one launch-time `claim` call per session is the main load. I have not checked today's price sheet, so treat "free at our scale" as likely, not confirmed. I will read the current pricing page before building and tell you if it is not.

**App Store privacy label**: adds **Identifiers > User ID** (the anonymous Unity player ID), used for App Functionality, not for tracking, not linked to a real identity. We collect no name, email or contacts. The share sheet is Apple's; the game never sees who the code was sent to.

**Without a server at all** it cannot be verified: a code checked only on the phone can be typed by its owner on a second install forever. So if you do not want UGS, my advice is to not ship rewards for invites.

## 2. Limiting abuse

- **Own code**: rejected by the server (same player ID), and by the game before it even asks.
- **One code, once, first day**: enforced by the server on the account's age and a "redeemed" flag.
- **Reinstalling to farm**: the anonymous ID lives in the Keychain, which survives deleting the app on iOS, so a reinstall is the same player and cannot redeem again. Erasing the phone or using a second device does make a new player. Against that there are three brakes: the reward needs the first evolution (a few minutes of real play per fake friend), the inviter is capped at 5 rewarded invites for life (25 cores, about one small core pack), and the invited side pays out once per install.
- **Left open on purpose**: someone with several devices can earn the 25 cores. Stopping that needs device attestation (App Attest), which I would not build for a 25-core ceiling.

## What the player sees (as you specified)

- "INVITE A FRIEND" row in SETTINGS with the player's code; the button opens the iOS share sheet with: "Play Robovore with my code ABC123 and we both get memory cores. https://apps.apple.com/app/id6840931589"
- "ENTER A CODE" on the same row during the first day of play, once.
- Invited player: 5 cores at the first evolution. Inviter: 5 cores each at next open, with a small popup. Cap 5. All four numbers and the milestone in config.
- Analytics: invite_shared, invite_code_entered, invite_reward_invited, invite_reward_inviter. Tests: own code rejected, second code rejected, reward only after the milestone, cap respected (against the same rules, run locally).

## What I need from you

1. OK to add the two UGS packages and to use Cloud Code and Cloud Save.
2. Cloud Code functions have to be deployed to your Unity project from the dashboard or the CLI. That is a publish step on your account: I will write the functions and you (or I, with your explicit go-ahead) deploy them.
3. The share sheet needs a small native iOS call (about 15 lines in the existing `RobovoreNative.mm`). No new package for that.
