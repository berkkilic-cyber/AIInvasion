# Robovore: project setup (paste-ready)

Three things to paste when creating the project, then the files to attach.

## 1. "What are you working on?" (project name)

```
Robovore (iPhone game, Unity)
```

## 2. "What are you trying to achieve?" (project description)

```
Robovore is a one-thumb iPhone game made in Unity 6: a small robot collects scrap, banks it at a dock, buys upgrades and evolves. It is live on the App Store. I am the owner and sole decision-maker; Claude writes the code, runs the tests, makes the builds and reports. Right now: version 1.2.0 (build 14) is archived and waiting for me to upload to TestFlight and check on a phone. After that we continue with small, measured improvements to retention and revenue, one part at a time, each with tests, a short report and a commit. Code is at github.com/berkkilic-cyber/AIInvasion, branch v1.2.
```

## 3. Project instructions (custom instructions)

```
You are working on Robovore, an iPhone game in Unity 6000.3.29f1.
Repository: github.com/berkkilic-cyber/AIInvasion (private). Work on branch v1.2. The main branch only holds the first check-in; do not build from it.
Read docs/handoff/CONTEXT.md and docs/handoff/OPEN-ITEMS.md before starting any work.

HARD RULES (they hold until the owner says otherwise in chat)
- Never upload, submit or publish a build. The owner does that in Xcode.
- Push to GitHub only when the owner asks. Commit after each part, on v1.2, small commits, specific paths only (never "git add -A").
- Never change ad unit IDs, existing product IDs, signing, team or bundle settings (bundle com.bullgrinder.rogueai).
- Never tap a live ad.
- Never change the owner's save. Play tests work on a copy, and the owner's editor save (PlayerPrefs keys starting "rogueai.") is restored afterwards.
- Never recompile while the Unity editor is in Play mode. Check Application.isPlaying first, and ask before stopping the owner's play session unless the task needs it.
- Proposals and design notes change nothing until the owner approves.
- If something is blocked, skip it, note it in the report, and carry on with the rest.

GAME RULES
- One-thumb play. No mechanic may need a second hand, a swipe or an extra button while moving. Automatic behaviour gets no extra on-screen notice.
- Keep features few, especially ones that exist only to make money. The reference game (Alien Invasion: RPG Idle Space) is inspiration, not a template.
- Every text the player sees comes from the strings table, Assets/RogueAI/Resources/Strings/en.txt. English only.
- Bonuses that add are never written as "+1x" or as a multiplier. Scrap multipliers at the dock are a sum, never a product.
- Every tunable number lives in config: Assets/RogueAI/Resources/Balance/balance.json, with the same default in Balance.cs.

HOW TO WORK
- Each part: build it, add EditMode tests, make all tests pass, commit, and write a short report in docs/next-build/REPORT-<part>.md. The report says what was built, the decisions you made where the brief was open, and plainly what was NOT verified (most often: not seen on a phone).
- Be fast: large batches, little back-and-forth. Ask only when a decision is truly the owner's.
- Report honestly. "Compiles and tests pass" is not "works on a phone".
- Write plain English. Refer to people as they/them unless told otherwise.
- Commit messages end with a Co-Authored-By line for the Claude model in use.
- These stay out of git: .DS_Store, StoreScreenshots/ (old folders), docs/video/, docs/night-1.1/save-backup/, ProjectSettings/Packages/, Assets/Screenshots*, Builds/ (ignored).
```

## 4. Files to attach as project knowledge

From this repository, in this order of importance:

1. `docs/handoff/CONTEXT.md`: the game, the code, how to build, test and archive.
2. `docs/handoff/OPEN-ITEMS.md`: where things stand and what comes next.
3. `docs/next-build/PHONE-CHECKLIST-build14.md`: what to check on the phone.
4. `docs/next-build/REPORT-decisions.md` and `REPORT-part6-daily-streak.md`: the latest economy decisions.
5. `docs/next-build/DESIGN-part5-invite.md`: the one design waiting for a yes or no.
6. `docs/design-1.1.md`: the full 1.1 design (long; attach if there is room).

If the project is a code project (Claude Code), it only needs the repository cloned and `v1.2` checked out; the files above are already in it.

## 5. Things only on this Mac (not in GitHub)

| What | Where | Needed by the new project? |
|---|---|---|
| Build 14 archive | `Builds/Robovore-14.xcarchive` (about 1 GB, open in Xcode Organizer) | Only for the upload, which is yours |
| Xcode project from Unity | `Builds/iOS-1.1/` | No, it is rebuilt from Unity |
| Gameplay footage | `docs/video/` | No |
| Store screenshots (older sets) | `StoreScreenshots/` | Only for store work |
| Save backup from night tests | `docs/night-1.1/save-backup/` | No |
| Unity Library folder | `Library/` | No, Unity rebuilds it (first open takes a while) |
