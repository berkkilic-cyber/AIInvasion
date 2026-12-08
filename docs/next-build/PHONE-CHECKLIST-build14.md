# Robovore 1.2.0 (build 14): phone checklist for TestFlight

Archive: `Builds/Robovore-14.xcarchive`. Not uploaded.

Before installing: in Unity Cloud, the Robovore project, Environments, create an environment named exactly `development` (lower case). Without it, analytics does not start on TestFlight installs.

Never tap a live ad. Use a registered test device, or buy the Ad-Free Pass in sandbox, to claim things that sit behind an ad.

## A. Fresh install (delete the app first)

1. **Launch:** the consent form, then Apple's tracking prompt. Answer it.
2. **Dashboard:** in the `development` environment, `att_answer` arrives with your answer. Nothing new appears in `production`.
3. **Free drone:** the gift card appears once, and the drone starts working. `drone_granted_free` arrives.
4. **Drones at work:** they fly out, pick up, unload at the dock, and leave the scrap near you alone. Watch the frame rate.
5. **Storage label:** the label over the dock counts up and stops at the cap (7,000 on the Hacked Vacuum with no STORAGE upgrade). Walking onto the dock empties it into the wallet with nothing to tap.
6. **STORAGE upgrade:** buy one level. The line reads "Bigger storage: up to 3.5 hours" and the cap on the label goes up (7,600 on the Hacked Vacuum).
7. **Pad crate, 60 s after launch:** the card shows about 1,600 early on. The amount paid matches the card.
8. **Pad wait:** after taking the crate, the pad stays empty for 12 minutes.
9. **Pad wait across a launch:** take a crate, close the app, reopen within 12 minutes. The pad stays empty until the 12 minutes are up. Then stay away longer than 12 minutes: the crate lands 60 s after launch.
10. **Flash offer:** the first one comes 2.5 to 4.5 minutes in, shows about 0.7 of the pad amount, and goes after 20 s. The next is 10 to 15 minutes later.
11. **Ad pause:** during a rewarded ad the game stands still, and nothing has moved on when it ends.
12. **Combat feel:** hit flash, squash, debris and varied sounds. No knockback, no camera shake. Watch the frame rate in a crowded fight.
13. **Shop text:** Double Scrap reads "Double all scrap you earn, forever". The Starter Pack reads the same with its scrap amount. No "+1x" anywhere.
14. **Sandbox purchase of Double Scrap:** the dock pays x2; a crate, a mission reward and the drone rate (watch the storage label fill) all double.
15. **Dashboard again:** the sandbox purchase is in `development`, not in `production`.
16. **Notification ask:** the game's own card comes first, then Apple's prompt. The NOTIFICATIONS row in settings turns it off and on. `notification_permission` arrives.

## B. Away from the game

17. **Storage-full notification:** close the app with drones working and wait. It does not arrive between 22:00 and 09:00. There is no Frenzy Room notification.
18. **Open from the notification:** the welcome-back card shows the storage. `notification_opened` arrives.
19. **Next day:** the missions-reset notification. At most two notifications in the day.
20. **After 24 hours away:** the comeback notification and its gift.

## C. Upgrade install over an existing save (install 1.1 first, play, then install this build)

21. Scrap, drones, upgrades and purchases are intact.
22. A drone storage holding more than the new cap keeps what it has.
23. A player who already owned a drone does not get the free one.

## D. Daily streak and bonus haul (added 8 December)

24. **First open of a day:** a gold line at the top left for 4 seconds, "Day 1 streak: +1% scrap", after any card has closed. It has no button and does not pause the game. A second open the same day shows nothing.
25. **Streak label:** a small gold "+1%" under the SCRAP multiplier pill. Never written as a multiplier.
26. **Next day:** "Day 2 streak: +2% scrap", and the label reads "+2%". `daily_streak` arrives in `development` with `day`, `bonus_pct`, `change`.
27. **Bonus haul:** every load banked at least 70% full is followed by the second-load offer, with no wait between offers.

## What has never been checked on a phone

Notifications, the tracking answer, the development environment, the carried-over crate wait, and frame rate with drones and in a crowded fight. Everything else on this list was checked in the editor or by tests only.
