---
codex: 1
project: Retro.FireRescue
code: RFR
layer: stories
status: living
updated: 2026-12-16
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# Retro.FireRescue — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| RFR-T1 | 2026-12-16 | docs | closed | Start the permanent ticket log in the ticket database | — |
| RFR-T2 | 2026-12-17 | feature | closed | Make the repo public and publish a playable WebGL build of Fire Rescue as its GitHub Page | https://mindattic.github.io/Retro.FireRescue/ (booted and played in headless Chrome) |
| RFR-T3 | 2026-12-17 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RFR-T4 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RFR-T5 | 2026-12-17 | feature | closed | Modern mode: real gravity and trampoline physics (continuous net, squash and spring, arcs and shadows) with varied jumpers - men, women, larger men and women, babies, dogs, cats - and the occasional parrot that just flies off; fair spawning by predicted landings | Arcade mode (key 3); -shots 07-12 arcade self-play: 117 points, 0 misses |
| RFR-T6 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RFR-T7 | 2026-12-17 | feature | open | Intake works as one: wire its features together and prove the epic's acceptance end to end | — |
| RFR-T8 | 2026-12-17 | feature | closed | Modern mode (key 4): 3D city-people meshes (Quaternius CC0, feet fixed in Blender for Humanoid) as ragdolls whose hips follow the fair predicted arcs, firefighters who walk back and forth with the trampoline, larger people and babies by bone scaling, dog/cat/parrot meshes, credits file | children done |
| RFR-T9 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RFR-T10 | 2026-12-17 | feature | closed | Title key 4 'MODERN' (best_modern, title '1 CLASSIC A  2 CLASSIC B  3 ARCADE  4 MODERN' shortened to fit 320px at 6px/char, game-over '1-4: AGAIN'), driven by an ArcadeSim instance. Compose in OnGUI: backdrop canvas, then a transparent URP RenderTexture (~1280x720) from an ortho camera (world x=canvas x, y=-canvas y, size 90 at (160,-90), directional light), then a transparent PixelCanvas overlay for HUD/floaters/panels. Load the committed meshes (Assets/ThirdParty, see THIRD_PARTY.md; they are not in a Resources folder yet - add a reference holder or move to Resources) and pose one mesh per sim Body at its Pos/Angle with animator Idle/Wave in windows (fit 13x18) and Walk/Gallop/Run clips (Worker.fbx carries Idle/Walk/Wave; Humanoid retargets to all people). Adults ~20px, babies ~0.45 scale + head 1.6, big people spine/hips x/z 1.4, pets ~8px, parrot flaps off. Attract demo Arcade -> Classic B -> Modern. Shots 13-modern-play..17-modern-gameover in ShotScript. README Play table/Modern section/Layout + 'made in code except Modern meshes'. Windows + WebGL builds. | 83a5337 |
| RFR-T11 | 2026-12-17 | feature | closed | Two Worker meshes recoloured tan/yellow with a red helmet prop at NetX-25 and NetX+16, Walk with animator speed from \|NetVel\| (Idle when still), holding a generated trampoline mesh between their hands whose middle dips by sim Dip at DipX. Check in the Modern screenshots. | 90b0c88 |
| RFR-T12 | 2026-12-17 | feature | closed | Runtime ragdoll from Humanoid bones (Rigidbody + capsule/box colliders + CharacterJoint sized from bone lengths); kinematic hips follow the sim Pos/Angle via MovePosition/MoveRotation so landings stay fair while limbs/head flop and spring on the trampoline; animator on in windows, ragdoll on in the air; Fallen goes fully limp then fades when the sim removes it. Keep physics counts WebGL-friendly; verify with shots 13-17 (no exploding limbs) and both builds. | 4a29768 |
| RFR-T13 | 2026-12-17 | feature | open | Modern mode: download the City People packs from My Assets via a batch-mode editor script, import, and compare against the Quaternius cast | Modern mode city people |
| RFR-T14 | 2026-12-17 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RFR-T15 | 2026-12-17 | feature | closed | App icon in assets (icon.ico, icon.png, icon-1024.png), drawn by MindAttic.Agency shared/make-app-icon.ps1; part of MAT-T703 | aa7784b |
| RFR-T16 | 2026-12-17 | feature | closed | Player icon set to Assets/icon-1024.png (Player Settings > Icon, every Standalone size), so the built game stops showing Unity's default icon; part of MAT-T703 | 6e252d9 |
| RFR-T17 | 2026-12-18 | feature | closed | Tour flag (--tour): a self-playing filmable showcase driven by the game's own bot through the player input path, looping modes and levels, high scores kept out of the real table, any key quits; run.ps1 Tour override; sounds for every player-facing event that lacked one | eb4236a |
| RFR-T18 | 2026-12-18 | fix | closed | Owner: people bounce off before they even hit the trampoline - the bounce triggers above/before the trampoline surface; make the bounce happen only on actual contact with the trampoline top | 02975c6 |
