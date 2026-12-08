# Part 6: daily streak

Status: built, compiles, all 34 edit-mode tests pass (3 new), committed on v1.1. Not pushed, no archive, nothing uploaded. Seen once in the editor: the "+1%" label is on screen. **The toast was not seen drawn** (it was waiting behind the welcome-back card when I looked). Not tried on a phone.

## What it does

- Each local calendar day the game is opened adds +1% to all scrap earned, up to +30%. Several opens in one day count once. A game left open over midnight counts the new day within 10 seconds.
- A missed day does not reset it: the bonus drops 3 points for each missed day, never below 0.
- A device date earlier than the last recorded day changes nothing: no day added, bonus kept, and the recorded day stays where it was.

## Where the bonus applies

| Source | How |
|---|---|
| Load banked at the dock | Added to the live multiplier: 1 + Double Scrap + ad boost + streak. Never a product of the parts. |
| Bonus haul (second load) | Double Scrap + streak, like the first load without the ad boost. |
| Drones, drone storage, offline income | Rate x (1 + streak), then Double Scrap doubles it. |
| Supply drops (pad, flash, golden) | x (1 + streak), then Double Scrap. |
| Boss and vault prizes | x (1 + streak), then Double Scrap. |
| Everything sized in "reward tanks": Frenzy Room, missions, comeback gifts, shop scrap | The reward tank now carries the streak. |

The earnings record that sizes supply drops is kept without the streak, as it is kept without Double Scrap, so a crate gets the streak once and not twice.

## What the player sees

- A small gold pill "+7%" at the right, under the SCRAP multiplier pill. Shown while the bonus is above 0. Always a percentage.
- Once on the first open of a day, a gold toast for 4 seconds at the top left, under the status rows (the log line's place): "Day 7 streak: +7% scrap", "Streak maxed: +30% scrap", or "Streak slipped to +4%". It does not pause the game and has no button. If a card is up at launch (welcome back, drone gift), it waits for the card to close.
- All four lines are in `en.txt` (`streak.*`).

## Config

`balance.json`, section `streak`: percentPerDay (1), maxPercent (30), lossPerMissedDay (3). Defaults in `Balance.cs`.

## Analytics

`daily_streak`, once per day when the bonus is updated: `day` (Integer), `bonus_pct` (Integer), `change` (String: up, down, max, same). The day is counted before analytics starts, so the event is kept on the device and sent when the service is up (the same way as `att_answer`). Environment is unchanged: test installs go to development. The event and its parameters still have to be added in the Unity dashboard.

## Decisions I made where the brief was open

1. **The day of a return adds nothing.** After a missed day the bonus only drops (7% becomes 4%, as in your example), and the day count restarts at 1. Growth resumes the next day. The one exception: a player who had nothing left to lose (bonus 0) starts again at day 1 with +1%, so nobody is shown "+0%" as a streak.
2. **At the dock, Double Scrap does not double the streak.** The dock multiplier is a sum (the existing rule), so Double Scrap + 7% is x2.07 there, not x2.14. Everywhere else Double Scrap doubles the total. Say if the dock should be x2.14.
3. **The SCRAP multiplier pill does not include the streak.** It still reads "SCRAP x2"; the streak is the separate "+7%" pill, so the bonus is never written as a multiplier. The WORTH line under the load bar does include it.
4. **"same"** is only sent if the config makes a day add nothing; with the present numbers the change is always up, down or max.
5. **ERASE PROGRESS** (test builds only) also clears the streak.

## Tests

`StreakTests`: the cap holds at 30; missed days take 3 each and never go below 0; a clock set back changes nothing.

## Not done, or not verified

- The toast on screen, and the look of both pieces on a phone.
- No balance run, as agreed. At the cap this is +30% on every source for daily players.
- `Builds/Robovore-14.xcarchive` was remade on 8 December from `4f01f42`, so it includes this part and the bonus-haul change. Not uploaded.
