# Robovore: context for a new session

Written 8 December 2026, at commit `4f01f42` plus this handoff folder, branch `v1.2`.

## The game

Robovore is a portrait iPhone game played with one thumb on a floating joystick. A robot drives through a lab, zaps equipment and hostile machines by itself, collects the scrap, and banks it at a dock. Scrap buys upgrades (Capacity, Range, Speed, Damage, Arms); enough upgrades unlock Evolve, which changes the robot's form (Vacuum, Hacked Vacuum, Quadruped, Humanoid, War Machine). Around that loop: bosses, vaults, guarded caches, the Foundry room, the Frenzy Room, daily missions, memory cores with permanent upgrades (the MEMORY tab), collector drones with a dock storage and away income, supply drops, local notifications, and a daily streak.

Money: rewarded ads (scrap multiplier ladder, supply drops, bonus haul, revive, mission x2), and in-app purchases (Double Scrap, Ad-Free Pass, Starter Pack, core packs, scrap packs, evolution offers, Scrap Vault). All in `Shop.cs` and `Ads.cs`.

## Identity

| | |
|---|---|
| Name on the store | Robovore (working names in code and notes: Rogue AI, AIInvasion) |
| Bundle | `com.bullgrinder.rogueai` |
| Apple team | `WH55FQQVFK` |
| App Store id | 6840931589 |
| Version in the project | 1.2.0, build 14 |
| Unity | 6000.3.29f1 |
| Repository | `github.com/berkkilic-cyber/AIInvasion`, private, branch `v1.2` |
| Local path | `/Users/berkkilic/AIInvasion` |

## How the code is laid out

Everything is in `Assets/RogueAI/`. There are no hand-built scenes or prefabs to wire: `PrototypeBootstrap.cs` builds the arena, robot, dock, camera and HUD at runtime. The HUD is immediate-mode (`OnGUI`) in `Hud.cs`, a very large file.

| Area | Files (in `Assets/RogueAI/Scripts/`) |
|---|---|
| Start-up, arena, rooms | `PrototypeBootstrap.cs`, `Territory.cs`, `RankGate.cs`, `StaticMerge.cs`, `LoadingScreen.cs` |
| Robot | `PlayerMover.cs`, `PlayerCombat.cs`, `PlayerHealth.cs`, `PlayerStats.cs` (prices, caps, reward tank), `RobotVisuals.cs`, `Collector.cs`, `Bullets.cs` |
| World | `Enemy.cs` (all machine definitions and rewards), `EnemySpawner.cs`, `Pickup.cs`, `PickupSpawner.cs`, `DroppedLoad.cs`, `GuardedCache.cs`, `FrenzyRoom.cs` |
| Dock and economy | `HomeDock.cs`, `Wallet.cs`, `Balance.cs` (config loader and defaults), `Memory.cs` (cores and permanent upgrades), `Missions.cs` |
| Drones | `Drones.cs` (behaviour), `DroneLogic.cs` (pure sums, tested) |
| Supply drops | `SupplyDrop.cs`, `DropLogic.cs` (pure sums, tested) |
| Daily streak | `Streak.cs` (`StreakLogic` pure sums, tested; `Streak` state in PlayerPrefs) |
| Notifications | `NotifyLogic.cs` (tested), native side in `RobovoreNative.mm` |
| Money | `Shop.cs` (IAP), `Ads.cs` (multiplier ladder, bonus haul), `AdNetwork.cs`, `Rating.cs` |
| Privacy and analytics | `Privacy.cs` (tracking prompt, consent, store-or-test check), `Telemetry.cs` (Unity Analytics events) |
| Look and feel | `Hud.cs`, `CameraFollow.cs`, `Fx.cs`, `Sfx.cs`, `MusicPlayer.cs`, `Haptics.cs`, `MaterialFactory.cs`, `ModelLibrary.cs`, `VirtualJoystick.cs`, `InputBridge.cs` |
| Text | `Strings.cs` reads `Resources/Strings/en.txt` |
| Footage (debug builds only) | `Showcase.cs`, `Editor/ShowcaseCapture.cs`, `Editor/ShowcaseShots.cs` |
| Build | `Editor/IosBuildSetup.cs`, `BuildKeep.cs` |
| Tests | `Editor/Tests/`: `DroneTests`, `DropTests`, `NotifyTests`, `StreakTests`. 34 EditMode tests, all passing at this commit |

Config: `Assets/RogueAI/Resources/Balance/balance.json` (sections include `drones`, `supplyDrop`, `notifications`, `streak`). Each value has the same default in `Balance.cs`.

Saves: PlayerPrefs, keys starting `rogueai.` (for example `rogueai.scrap`, `rogueai.form`, `rogueai.level.0` to `.3`, `rogueai.streak.*`).

The top-level `README.md` describes the first prototype. Its "Where to tune things" table is still a useful map; the rest is out of date.

## How scrap multipliers work (the rule most easily broken)

- At the dock: `Ads.Multiplier = 1 + Double Scrap (+1) + ad boost`. A sum, never a product. `Ads.BankMultiplier` adds the streak on top: Double Scrap with a 7% streak is x2.07 (the owner confirmed this, not x2.14).
- Every other source (drones, supply drops, prizes, missions, Frenzy Room, gifts): amount x `Streak.Factor` x `Shop.DoubleFactor`.
- `PlayerStats.RewardTankValue` already carries both, so anything sized in "reward tanks" must not apply them again.
- The earnings record that sizes supply drops is kept without Double Scrap and without the streak, so neither is counted twice.
- Scrap bought with money is never doubled.

## Analytics and privacy

- Unity Analytics. Installs that are not from the App Store (editor, Xcode, TestFlight, debug) go to the Unity environment `development`; store installs go to `production`. The check is `Privacy.StoreBuild`.
- Start-up order on a phone: loading screen closes, about 1.2 s later Apple's tracking prompt, then Google's consent form where it applies, then ads and analytics start.
- Events must exist in the Unity dashboard to be recorded. Recent ones: `att_answer` (status), `daily_streak` (day, bonus_pct, change), `drone_granted_free`, `notification_permission`, `notification_opened`; the String reward parameter is named `reward_kind`.

## Working in the editor through MCP for Unity

- Two Unity editors are often open (AIInvasion and another project). Call `set_active_instance` for AIInvasion first, and again after a reconnect.
- To compile after editing scripts: confirm `Application.isPlaying` is false, run `UnityEditor.AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate)`, wait 15 to 20 s, then read the console for errors.
- `execute_code` works with `compiler: codedom` and full type names (`RogueAI.Streak`, not `Streak`).
- Tests: `run_tests` in EditMode, then `get_test_job` with a wait. Tests cannot start in Play mode.
- The editor stops advancing game time when it is not the front app. For a play test set `Application.runInBackground = true` and bring the editor forward, or frames do not advance.
- Play tests: back up the owner's `rogueai.*` PlayerPrefs first and restore them after. Log to a file, not to memory.
- If `execute_code` fails with no message and the console says the tool is disabled, the editor-side bridge lost its registrations: stop Play, restart the bridge (`MCPServiceLocator.Bridge.StopAsync()` then `StartAsync()` from a temporary `[InitializeOnLoad]` script), then delete the script.

## Making an archive (only when the owner asks; never upload)

1. Stop Play mode. Build iOS from Unity into `Builds/iOS-1.1` (MCP: `manage_build action=build target=ios output_path=Builds/iOS-1.1`).
2. In `Builds/iOS-1.1`:
   ```bash
   xcodebuild -workspace Unity-iPhone.xcworkspace -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS -archivePath ../Robovore-<build>.xcarchive -allowProvisioningUpdates archive
   ```
   It takes several minutes; run it in the background and keep the log.
3. Check the result: version and build with PlistBuddy on the archive's `Info.plist` (`:ApplicationProperties`), and that new event names are in the binary's `global-metadata.dat` (`LC_ALL=C grep -a -o <name>`). `Showcase` must not appear in a release build.
4. Open it for the owner: `open -a Xcode <archive>`. Distribute App is theirs.

The build number must go up for every upload (ProjectSettings, iPhone build number).

## History in one paragraph

1.0 was the core loop. 1.1 (builds 10 to 13) added bosses, vaults, the Foundry, the Frenzy Room, missions, memory cores, drones, the shop and the ad ladder; its design is `docs/design-1.1.md` and its reports are in `docs/night-1.1/`. 1.2.0 (build 14, "next build") is in `docs/next-build/`: independent drones with a dock storage, supply drops sized from the player's own earnings and made rarer, a free first drone, local notifications, combat feel, Double Scrap on every earned source, a drone storage cap, the test analytics environment, the tracking answer event, the bonus haul without its 4-minute limit, and the daily streak.
