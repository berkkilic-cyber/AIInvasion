# Part 4: combat feel

Status: built, compiles, committed on v1.1. Not pushed, no build made. **Frame rate in a crowded fight is not measured** (see the end). Not tried on a phone.

## What a hit does now

- **White flash for 2 frames** on every hit (`feel.hitFlashFrames`). It was white for about 5 frames before.
- **Squash**: the body is pressed down 10% and springs back, overshooting once, in 0.22 s (`feel.squash`, `feel.squashSeconds`). Only the body is scaled. The machine does not move, so a target never slides out of range.
- **Sound**: the hit sound's pitch wanders 12% either way and is never the same twice in a row. It now plays where the hit lands, so bullets have it too (before, only beams did).

## What the killing blow does

- **Debris**: 8 pieces in the machine's colour burst out where it fell (`feel.debrisPieces`).
- **Kill sound** with 15% pitch variation.
- **No knockback.** I built it (the wreck thrown away from the shot), you looked at it and asked for it to go, so it is removed: code, config and all. Nothing in the game is knocked back, on a hit or on a kill.

## Camera shake

- Light on a kill, a little on each hit on a boss, stronger when a boss dies. Sized as a share of the camera's distance so it looks the same in every form.
- A stronger shake replaces a weaker one; they never add up, so a crowd dying together does not throw the screen about. None on the dock.
- **SETTINGS has a CAMERA SHAKE row**, ON / OFF.

## DPS and balance

Not changed. The only lines touched in `Enemy.cs` and `PlayerCombat.cs` are the flash, the squash, the sounds and the debris at death; no line that computes or applies damage, health, range or attack timing was edited. I did not re-measure DPS.

## Config

`balance.json`, section `feel`: hitFlashFrames, squash, squashSeconds, debrisPieces, killShake, bossKillShake, bossHitShake, shakeSeconds, hitPitchSpread, killPitchSpread.

## Not done, or not verified

- **Frame rate in a crowded fight: not measured.** The editor only renders at full speed while it is the front window, and it would not stay in front during my test runs (they ran at under 1 frame a second, which says nothing). The new work per hit is small: a scale change and a material swap that was already there; per kill, 8 particles. It needs a look on a phone.
- I saw the flash in a captured frame. I did not get a clean recording of the squash, the debris or the shake, so their look is judged by you, not by me.
- No tests were added for this part (your list has none for it).
