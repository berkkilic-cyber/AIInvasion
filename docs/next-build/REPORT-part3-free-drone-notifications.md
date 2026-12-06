# Part 3: free first drone, storage and notifications

Status: built, tested in the editor, committed on v1.1. Not pushed, no build made. **The notifications themselves have not run on a phone**: the editor cannot schedule or show them.

## Free drone

- At the first evolution (Vacuum Unit to Hacked Vacuum) a drone arrives: a card with the drone, one line ("It collects scrap for you, even while you are away.") and one button, GOT IT. The game waits under it. Picture: `part3-drone-arrives.png`.
- A player already past the first evolution with no drone gets the same card at the next launch.
- A player who owns drones keeps them and gets no card.
- It is decided once per save (`rogueai.drone.free`). If the app is closed while the card is up, the card comes back.
- The second drone is still bought with cores in MEMORY at the price it had (15). The first used to cost 5; that price is now never charged.

## Storage

Most of this came with Part 1. What this part adds is the display.

- Drones deliver into the dock storage; when it is full they park over the dock with rotors idling. Walking onto the dock empties it. Away from the game it fills at the same rate until full.
- **New: a label over the dock** shows what is in it, "DRONES 70,136 / 1.5M", and turns gold and reads "DRONES FULL" when it is. It is hidden while the robot stands on the dock. Picture: `part3-storage-label.png`.
- Capacity: `drones.storageHours` = 3, so one drone fills it in 3 hours (9,000 scrap at the Hacked Vacuum, 90,000 at the Quadruped, 207,000 at the Humanoid, before upgrades).
- Capacity upgrades cost cores: STORAGE in the MEMORY tab (it was AWAY HOURS), +0.5 h a level, five levels, at the prices AWAY HOURS had.

## Notifications

Local only. Nothing is sent anywhere and there is no server.

**Permission**
- Asked when the first drone arrives, right after its card: our own card first ("Want to know when the drone storage is full and new missions are ready? At most 2 a day, never at night." ALLOW / NOT NOW), and only on ALLOW the iPhone's own prompt. Picture: `part3-notification-question.png`.
- Never at first launch. The package's own "ask at launch" switch was **on by default**; I turned it off.
- NOT NOW, or a no to the iPhone's prompt, is final: the game does not ask again.
- A player who already owns drones (so never sees the arrival card) is shown our card once at the next launch.
- SETTINGS has a NOTIFICATIONS row, ON / OFF. Turning it on asks the iPhone if it was never asked; if the iPhone has them blocked the row says "Turned off in iPhone Settings" and the button opens those settings.

**Types**

| Type | When it is wanted |
|---|---|
| Drone storage full | when the storage will be full, worked out from the drones' rate |
| Daily missions reset | local midnight (so it lands at 09:00) |
| Frenzy Room ready | 8 hours after leaving, once the player has found the room (see below) |
| Comeback, 24 hours | 24 hours after leaving: "Come back for N scrap" |
| Comeback, 3 days | 72 hours after leaving, a bigger gift |

**Limits** (all in `balance.json`, section `notifications`)
- At most 2 on any one day (`maxPerDay`). When a day has more, the order kept is: storage full, comeback, Frenzy Room, missions.
- None from 22:00 to 09:00 local (`quietFromHour`, `quietToHour`): one that falls in the night waits for 09:00.
- None within 2 hours of leaving the game (`minHoursAfterPlay`).
- Two are never closer than an hour (`minGapMinutes`), so two that both wait for 09:00 come at 09:00 and 10:00.
- Everything pending is cancelled when the game opens, and scheduled afresh when it goes to the background or quits.

Example, from the editor on your save, leaving at 23:51 on Sunday: wanted were storage full Mon 05:06, missions Mon 00:00, Frenzy Mon 07:51, comeback Mon 23:51 and Wed 23:51. Scheduled: storage full Mon 09:00, Frenzy Mon 10:00, comeback Tue 09:00, comeback Thu 09:00. The missions one lost its place on Monday to the cap.

**The comeback gift**: 1 full tank after 24 hours away, 3 full tanks after 3 days (`comebackGiftTanks`). It is paid when the game opens, with a line in the log, to every player who was away that long, whether or not they allowed notifications. Scrap only.

## Decisions I made for you

1. **The Frenzy Room has no clock.** It refills as soon as the robot walks ten metres away, so it is always "ready". The notification therefore fires a set time after leaving (`frenzyHours`, 8). Set it to 0 to drop that type.
2. **The comeback gift goes to everyone who comes back**, not only to players who allowed notifications. Otherwise declining would cost scrap.
3. **Existing drone owners are asked about notifications at their next launch**, since they will never see the arrival card.
4. `drone_bought` is now sent as `drone_purchased`, the name in your list. Old dashboards on `drone_bought` will stop filling.

## New package

`com.unity.mobile.notifications` 2.5.0 (Unity's own Mobile Notifications). It is what schedules a local notification on iOS and shows the permission prompt; the game had no way to do either. Its settings are in `ProjectSettings/NotificationsSettings.asset`: ask at launch **off**, push notifications **off**.

## App Store privacy and review

- **Privacy label: no change.** Local notifications collect nothing and send nothing. No device token is requested (push is off).
- **No new capability or entitlement.** Push Notifications is not added to the app; signing and bundle settings are untouched.
- **No new Info.plist purpose string** is needed for notifications.
- **Guideline 4.5.4**: notifications must be optional and promotional ones need an opt-in and an opt-out. The game works without them, our card is the opt-in, the SETTINGS row is the opt-out. The comeback messages are the ones a reviewer would call promotional; they are covered by the same opt-in.
- Possible noise, not a rejection: Apple sometimes emails "Missing Push Notification Entitlement" (ITMS-90078) for Unity apps because the engine contains the push callbacks. It is a warning only. I have not built, so I do not know whether this build triggers it.
- I did not check whether the package ships its own privacy manifest.

## Analytics

`drone_granted_free` (`how`: evolution or launch, `form`), `drone_purchased`, `drone_storage_full`, `drone_storage_collected`, `notification_permission` (`answer`: allowed, declined_card, declined_system), `notification_opened` (`type`). The comeback gift sends the existing `reward_claimed` with placement `comeback_24h` or `comeback_3d`.

## Tests

`NotifyTests.cs`, 7 tests; 23 of 23 pass with the others: the free drone is granted once (not before the first evolution, at it, to an existing player with none, never twice, not to an owner); nothing in the quiet hours (fixed cases and 300 random plans); nothing within two hours of playing; at most two a day and the important ones stay; two pushed to the morning are kept apart; the comeback gift needs a day away; every line is in the strings table. Storage stopping at capacity in play and away is in `DroneTests.cs` (Part 1).

## Not done, or not verified

- **Nothing here has run on a phone.** The code that talks to iOS is compiled out in the editor. I compiled it once against the package to be sure it builds, but scheduling, the prompt, tapping a notification and the settings link are untested.
- The arrival card was checked for the "next launch" case. The "at the first evolution" case uses the same code but I did not play a new game up to the evolution.
- The comeback gift was not seen paid in play (its rule is tested).
