# Raja Muara slice 4 · The friend Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Once Raja Muara is met, about a third of clear-night fishing sessions see him pass once under the jetty while
Satria waits; Arlo greets him when he is there, and each pass adds one to the journal's "Seen again".

**Architecture:** `RajaMuara.Passes(rng)` is the rule: post-game, met, night, a clear sky, then a 1 in 3 roll. The roll
uses the view's dice only when the rest holds, so every other seeded session keeps its sequence. `FishingView.Show`
asks it once per session. The first wait that begins with the night still holding starts the pass. The pass runs 14 s
on its own clock, whatever the float does. `Catches.SeeAgain` counts it, and `FishingScene` draws it as mock B
section 5: his silhouette in the deep night blue, blended at .28 under the jetty, with 12 glowing spots along his flank.

**Tech Stack:** Unity 6.6, C#.

**Spec:** `docs/superpowers/specs/2026-12-05-raja-muara-design.md` ("Raja Muara as a friend", `Passes`, the friendly
pass line); mock B section 5 (`docs/superpowers/specs/2026-12-05-raja-muara-mock.html`, `friend()`).

## Global Constraints

- Arlo's line: "Look, there he goes again. Come to say hello." / "Lihat, dia lewat lagi. Menyapa, katanya." It is said
  only when he is there; while Satria dozes it is a subtitle (`Speak` already does this).
- The pass happens awake or dozing. He cannot be hooked: the bite is untouched.
- The mock's pass: 14 s, x from 340 to 60 (the frame's left edge), top at y 126. Swim frame `floor(t*2.5) % 4` of the
  hook-gone frames. Silhouette `#1b2350` at .28. Spots at `(x+20+i*6, 155+(i%2))` for i < 12, `#7fe8ff`, or `#d8fbff`
  when `(floor(t*4)+i) % 3 == 0`.
- Staging and test hygiene as in slice 3. The temp capture tests are never committed.

## Review Focus

- A session that rolls the pass on a night that clouds over before the first wait: no pass, nothing counted.
- Esc during the pass: the next session starts clean, and the count is already saved.
- Seeded sessions before he is met keep their dice (no extra roll).

---

### Task 1: The pass

**Files:** `Fishing/RajaMuara.cs`, `Fishing/Catches.cs`, `UI/FishingView.cs`, `Fishing/FishingScene.cs`,
`Resources/Lang/id.json`, `Tests/PlayMode/RajaMuaraTest.cs`.

- [ ] Failing tests:
  - `HePassesOnlyOnceMetOnAClearNight` (rule, a die that always rolls 0, one condition broken at a time, plus a die
    that rolls 1);
  - `HePassesUnderTheJettyAndIsSeenAgain` (a seed that rolls the pass: the pass starts in the first wait, `SeenAgain`
    goes to 1, Arlo says the line, it ends after 14 s and does not come back that session);
  - `NoPassOnAnotherRoll` (a seed that does not: the wait goes to the bite with no pass);
  - the line's Indonesian is added to `EveryMemoryLineHasItsIndonesian`.
- [ ] Implement, capture against mock B section 5, run the tests, commit
  `feat(postgame): Raja Muara passes under the jetty on clear nights, and the journal counts it`.

### Task 2: Docs and the whole suite

- [ ] Devlog `docs/devlog/112-raja-muara-teman.md` with captures in `docs/devlog/img/112/`; a `GAME-CONTEXT.md` decision.
- [ ] Full PlayMode suite (temp tests moved out). Commit `docs(postgame): the friend, devlog 112 and its decision`.
  Push, then open the PR with the `pr` skill (no review loop).
