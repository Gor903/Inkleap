# Inkleap — plan

Concept images: `~/Desktop/games/game-artifacts/Inkleap/docs/concept/` (style sheet, menu, level
select, three gameplay shots, storyboard GIF + frames, one layout sketch per level, difficulty curve).
Level data and the bot that proves every level clears: `concept/levels.json`, `concept/src/levels.py`.

## 1. Goal and name

A one-tap rhythm runner on paper. **Pip**, a drop of red seal ink, runs across an ink-wash scroll on
its own; the player taps to leap thorns, torn gaps and stone, in time with an original track.
Ten hand-built levels, each adding one new thing to leap. Calm look, tight timing.

| Name idea | Why | Collision check (26 Dec) |
| --- | --- | --- |
| **Inkleap** (recommended) | says the game in one word | no game or app found by that name |
| Brushbeat | rhythm + brush | none found |
| Sumi Hop | the style + the verb | none found ("Sumi Sumi" is an unrelated puzzle) |

Package `com.gor903.inkleap`, companyName `Gor903` (ACCOUNT.md recommendation). Free with ads.

**Our own design, not a copy of any game:** a round ink drop (no cube), rice paper and ink wash (no
neon, no glow, no pulsing geometric backdrops), no portals, no mode or gravity switches, no jump rings,
no in-world "Attempt N" text, original music generated in-house, original level layouts.

## 2. Core loop

1. Pick a level → Pip starts running at the track's tempo (1 beat = 1 unit of ground).
2. Tap to leap; obstacles sit on the beat grid, so a leap on the beat is (almost) always right.
3. Touch a thorn, a stone's side, a pressed seal, or fall in a gap → ink burst, restart in 0.8 s
   (no menu in between; a faint red blot stays where you died for the next try).
4. Reach the standing enso circle at the end → the red **CLEAR** seal stamps the page → results.
5. Collect up to 3 hidden plum blossoms per level for trails (§6). Replay for blossoms and best %.

## 3. Controls and physics

- **Tap anywhere** = leap. Nothing else in gameplay; pause is a button in the corner.
- Tap buffer: a tap up to ¼ beat before landing fires on landing (no eaten inputs).
- Leap: airtime 2 beats, peak 1.5 units. Lotus bounce: airtime 3.6 beats, peak 4.9.
  Wind zones halve gravity (leap airtime 4 beats, peak 3). Values live in a config asset.
- Pip is a disc of radius 0.25; hitboxes are forgiving (thorn hitbox is the inner 52% × 68%).
- The run is beat-locked: position = song time × speed, read from the audio DSP clock, so audio and
  motion never drift. Calibration slider (±150 ms) in Settings.

## 4. Levels

Built from 8-beat phrases (a library of 30), verified by a bot: every level is cleared by single taps,
and its tap windows are measured. Numbers below are the bot's, not estimates.

| # | Name | BPM | New thing (one per level) | Length | Taps | Tightest / median window |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | First Stroke | 100 | ground thorns: single, double | 77 s | 15 | 262 / 562 ms |
| 2 | Torn Page | 104 | gaps in the paper | 74 s | 17 | 252 / 541 ms |
| 3 | Stone Steps | 108 | stone blocks: land on, drop off, stairs, triple thorns from a step | 80 s | 25 | 139 / 521 ms |
| 4 | Lotus Pond | 112 | lotus pads: automatic high bounce over long gaps and onto ledges | 77 s | 16 | 134 / 502 ms |
| 5 | Hanging Ink | 116 | thorns hanging from above: rests where leaping kills | 75 s | 21 | 162 / 485 ms |
| 6 | Paper Bridge | 120 | bridge planks that crack, then fall on the beat | 72 s | 29 | 125 / 469 ms |
| 7 | Kite Wind | 124 | wind zones: half gravity, long floating leaps | 70 s | 22 | 121 / 454 ms |
| 8 | Seal Press | 128 | seal stamps press down on the beat: stay low under them | 71 s | 23 | 146 / 439 ms |
| 9 | Ink Fog | 132 | fog hides the page; ground ripples and the music mark obstacles | 73 s | 30 | 114 / 426 ms |
| 10 | Last Seal | 136→144→152 | everything, and the tempo rises twice | 73 s | 33 | 110 / 370 ms |

Difficulty rises on two axes: the median timing window shrinks every level (562 → 370 ms) and BPM
climbs (100 → 152); tap density climbs with dips on the level that introduces a mechanic (4 and 8),
so each new idea gets breathing room. Per-level sketches: `concept/levels/L01…L10`.

**Level gate (tests):** every shipped level is cleared by the bot; every obstacle lies on the
¼-beat grid; tightest window ≥ 100 ms; no phrase seam kills a clean run; 3 blossoms reachable.

## 5. Scoring and progress

- Per level: best %, cleared or not, blossoms 0–3, tries. Total blossoms shown on the menu (x/30).
- Level n+1 unlocks when level n is cleared. Any cleared level can be replayed.
- Progress bar with a mark at your best %. "try N" counter in the HUD (not in the world).
- Save: local file (versioned, corrupt file → defaults), no account, no cloud.

## 6. Rewards

- **Trails** (cosmetic, gameplay-neutral): 6 dry-brush trails unlocked at 0, 5, 10, 15, 20, 30
  blossoms — sumi grey, red ribbon, cherry petals, splash dots, gold leaf, double stroke.
  Trails never change the hitbox (test).

## 7. Monetisation (EARNING-STRATEGY line to add)

| Placement | Type | Rule |
| --- | --- | --- |
| Menu and level select | **banner** (adaptive, bottom) | never during a run |
| After a level-complete card, or leaving a level to the menu | **interstitial** | at most one per 3 min, never in the first 5 min of a session, never after a death-restart |
| "Continue from this bar" after a death | **rewarded** | once per try, resumes 1 bar before the death; a level cleared with a continue is marked "assisted" (still unlocks the next level, blossoms keep) |
| `remove_ads` | **IAP, one-time, $2.99** | removes banner and interstitials; the rewarded continue stays optional |

Until live IDs exist the repo uses Google's test IDs (CLAUDE.md §7). Product created after the first
internal upload (§8). Consent: UMP form where required; Data safety and privacy policy updated.

## 8. Visual style — theme Sumie (unity/_shared/THEMES.md)

| Role | Colour | Used for |
| --- | --- | --- |
| Background | `#F1EAD9` | rice paper, with fibre noise and a vignette |
| Accent 1 | `#1B1B1B` | ground stroke, thorns, stone, text |
| Accent 2 | `#4A4A4A` | bridge planks, lotus pad, wind kite |
| Accent 3 | `#6B6B6B` | ink-wash mountains, wind gusts, locked UI |
| Foreground | `#D7381F` | Pip, seals, blossoms, lotus heart — the only red |

- **Background:** 3 layers of blurred ink-wash mountains with parallax, a mist band, an enso moon.
  The ground is one thick brush stroke with beat ticks under it (longer on the bar).
- **Obstacles:** curved brush thorns; torn-paper gaps with dark wash below; black stone with
  dry-brush grain; lotus = grey pad, white petals, red heart; hanging thorns on a brush beam;
  bridge planks (hollow and cracking before they fall); seal stamps with a red face and a ground
  shadow that darkens as they come down; wind = grey gust strokes and a kite; fog = white wash with
  ripples on the ground where obstacles stand; end gate = a standing enso circle.
- **Pip:** a red ink drop with a darker rim, a paper highlight, two dot eyes that blink. Squash on
  landing, stretch on takeoff, a small bob on every beat.
- **Effects:** trail = dry-brush bristles fading red → grey; leap = 4–5 red droplets flicked back;
  landing = an ink ripple on the ground; death = ink burst (22 droplets), short screen shake, a
  paper fade, restart; clear = the CLEAR seal slams on the page, then the results card.
- **UI:** Noto Serif Display Black titles, Noto Sans labels (OFL); buttons are brush strokes, Play
  and Next are red pills; level select is a brush path through 10 enso nodes with seals on cleared ones.
- **Audio:** original tracks generated by our own script (koto-like plucks, taiko, shakers, a pentatonic
  melody), one per level at its BPM, rendered to OGG at build time. SFX: brush swish on leap, paper
  tap on land, ink splash on death, a stamp thud on clear. Haptic tick on death.

## 9. Screens

Menu · Level select · Game (HUD: pause, progress + best mark, try N, blossoms) · Pause (resume,
restart, levels, calibration) · Results (%, tries, blossoms, Retry, Next) · Continue offer (rewarded)
· Trails · Settings (music, sfx, haptics, calibration, privacy, ad choices, restore purchase).

## 10. Platform and tech

- Unity 6000.6.4f1, URP 2D, Android ARM64, **landscape locked**, min API 26 / target 36 (ACCOUNT.md).
- Permissions: `INTERNET`, `ACCESS_NETWORK_STATE` (ads), `VIBRATE`, billing via Play Billing.
- `Core/` has no UnityEngine reference (test): beat clock, physics step, collision, level model,
  phrase builder, bot solver, scoring, save model, ad pacing rules. Mirrors `concept/src/levels.py`.
- Level data: one JSON per level generated from the phrase library, committed under `Assets/`.
- 60 fps target; no per-frame allocations in the run loop; obstacles pooled.

## 11. Testing

- **EditMode (TDD):** physics (airtime, peak, lotus, wind), collisions per obstacle, tap buffer,
  plank and stamp timing, every level passes the gate (§4) with the C# bot, beat clock vs DSP time,
  progress/unlock/blossom rules, save round-trip + corrupt fallback, ad pacing (3 min, first 5 min,
  never after a death), remove-ads entitlement, trail never changes hitbox.
- **PlayMode (CI):** a bot plays level 1 through real input to the CLEAR seal; every screen opens;
  death → restart in under 1 s.
- **Needs your eyes:** tap feel and audio latency on the S24, readability in fog, the look.

## 12. Out of scope for v1

Level editor, online leaderboards, iOS, more than 10 levels, localisation beyond English.
