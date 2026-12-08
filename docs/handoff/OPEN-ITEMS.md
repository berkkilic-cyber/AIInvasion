# Robovore: where things stand, and what to work on

As of 8 December 2026.

## State

- Branch `v1.1` is on GitHub and matches this Mac. Working tree clean apart from files kept out of git on purpose.
- Version 1.2.0, build 14. Archive made from commit `4f01f42`: `Builds/Robovore-14.xcarchive` (on the Mac only). **Not uploaded.**
- 34 EditMode tests pass.
- Nothing in 1.2.0 has been run on a phone.

## Waiting on the owner

1. **Upload build 14** from Xcode Organizer (Distribute App).
2. **Unity dashboard:** an environment named exactly `development` must exist, or TestFlight installs send no analytics. (Asked for earlier; not confirmed done.)
3. **Unity dashboard:** add the event `daily_streak` with `day` (Integer), `bonus_pct` (Integer), `change` (String). Check that `att_answer`, `drone_granted_free`, `notification_permission`, `notification_opened` and the parameter `reward_kind` exist too.
4. **Phone pass** with `docs/next-build/PHONE-CHECKLIST-build14.md`.
5. **Yes or no on part 5, invite a friend** (`docs/next-build/DESIGN-part5-invite.md`). It needs two Unity packages, Cloud Code and Cloud Save, and a deploy on the owner's Unity account. Nothing is built.

## Never verified (be honest about these in any report)

- On a phone: notifications, the tracking answer, the `development` environment, the crate wait carried across launches, frame rate with drones and in a crowded fight.
- The daily streak toast has not been seen drawn, even in the editor (a card was covering it). The "+N%" pill was seen in the editor only.
- Double Scrap on the new sources was checked by tests of the sums, not by buying it in a running game.
- The bonus haul change (no 4-minute limit) was not played through.
- No balance run was made for the daily streak. At the cap it is +30% on every source for daily players.

## Known soft spots

- With all drone upgrades at 5 the storage sits at its cap. The cap now grows with the STORAGE upgrade (0.35 + 0.03 per level, as a share of the next evolution's price); the upgrade's line of text was not re-checked against every stage.
- A phone clock set forward shortens the supply drop wait. Nothing guards against it. (A clock set back is handled, for drops and for the streak.)
- `Hud.cs` is one very large immediate-mode file. Changes there are easy to get wrong; look at the screen after any change.
- The top-level `README.md` describes the first prototype and is out of date.
- GitHub's default branch is `main`, which holds only the first check-in. All work is on `v1.1`. Merging or changing the default is the owner's call.

## "What do you want to work on?" Ready-made first messages

Pick one and paste it as the first message in the new project.

**A. After the phone pass (most likely next)**
```
I ran build 14 on my phone with the checklist. Here is what I saw: <notes>. Fix what is broken, smallest change first, tests for each fix, one commit per fix, and a report in docs/next-build/REPORT-build14-phone-fixes.md. Raise the build number to 15. Do not archive until I say.
```

**B. Check the streak and bonus haul in the editor before I upload**
```
Before I upload build 14: in the editor, on a copy of my save, show me the daily streak toast actually drawn (all three texts), the "+N%" pill, and a bonus haul offered on a load that is at least 70% full. Screenshots in docs/next-build/. Restore my save afterwards. Change no code unless something is wrong; if it is, tell me first.
```

**C. Balance check for the streak**
```
Run the scripted games again with the daily streak at +0%, +15% and +30% and tell me how the time per form changes at each stage. Report only, change nothing. docs/next-build/REPORT-streak-balance.md.
```

**D. Invite a friend (part 5)**
```
Go ahead with part 5 as designed in docs/next-build/DESIGN-part5-invite.md. First read today's Unity pricing for Cloud Code and Cloud Save and tell me the cost at 10,000 daily players. Then build it behind a config switch that is off. You write the Cloud Code functions; I deploy them.
```

**E. Read the numbers after TestFlight**
```
Build 14 has been on TestFlight for <N> days. Here are the exports from the Unity dashboard (development environment): <files>. Tell me what the daily_streak, drone and supply drop events say, and propose at most three changes, ranked. Change nothing until I approve.
```

**F. Housekeeping**
```
Bring the top-level README.md up to date with the game as it is in 1.2.0, and tell me whether main should be moved to v1.1. Do not change branches or push without asking.
```
