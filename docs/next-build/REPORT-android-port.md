# Report: Android version, first pass (from live 1.2)

Branch `claude/project-thread-s3b5cg`, from `v1.2`. The first test APK compiled without errors, passed 36 of 36 EditMode tests and ran in an Android 14 emulator. **Not run on a real phone.** Nothing was uploaded or submitted.

The emulator run found two bugs, fixed afterwards: analytics failed to start at launch, because Google's consent kit answers on another thread on Android, and the first Back press was ignored. The second APK (commit f4ca98e) confirmed both fixes in the emulator: 7 fresh launches without errors, analytics data leaving for Unity, and the first Back press working in 5 of 5 launches. The first evolution, the drone and notification cards, a test ad, test purchases and a 1080x1920 screen were also checked.

## What was built

- **Ads:** Android has its own ad unit slot in `AdNetwork.cs`. Until the Android app exists in AdMob, the project carries Google's sample app ID and only test ads can show. The iPhone IDs are unchanged.
- **Test or store:** an Android app cannot tell a test install from a store install, so the build decides. `Robovore > Android > Test APK` is the one to send to someone directly: test ads, free test purchases (prices read TEST) and development analytics. `Ad check APK` is the same but asks for our own ad unit and registers the phone as an AdMob test device; it is for the owner's phones only and has not been compiled yet. `Play test bundle` is for Google Play's test tracks: test ads, but Google's own purchases. `Robovore > Android > Store bundle` gives the real ones, and stops while the ad IDs or upload key are missing. Any other Android build counts as a test build.
- **Consent and region:** the consent form's saved answers and the phone's region are read on Android. Without this, analytics stayed off in Europe and whenever Google's check failed.
- **Notifications:** the same plan as iPhone, with Android's permission, channel, icon and tap reporting.
- **Haptics:** Android's own click effects from Android 10, a short buzz before that.
- **Rating and wording:** the rating link opens the game's Google Play page. Three lines have Android wording in the strings table.
- **Back button:** closes the card on top. With nothing open it leaves the game, like Home. The "robot destroyed" and notifications cards need a tap.
- **Settings:** targets Android 16 (API 36), 64-bit ARM, with an adaptive icon made from the present one.

## Decisions to check

1. "Yes" on the rating card opens Google Play in place of a rating prompt inside the game. The prompt needs one more Google package.
2. Closed testers should get the Play test bundle (test ads), so their taps never count as live ad clicks.
3. The Android ID is still `com.bullgrinder.rogueai`. If a publisher releases the test, give them a separate ID.

## Not verified

- A real phone: speed, dragging, haptics, sound, Android 16 and its back gesture.
- That the analytics events arrive in the `development` environment (the traffic is encrypted).
- The second evolution, bosses and later areas on Android.
- Real Google Play purchases, the consent form in Europe, and the Google Play rating link.

## Still needed from the owner

- The Android app and rewarded unit in AdMob, or the publisher's.
- The upload key, made and kept by the owner.
- The ten products in Play Console, before purchases can be tested.
