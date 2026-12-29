# Demo Player Roadmap

## Objective
Create a reusable Counter-Strike: Source spectator-style demo player. The existing Codex prototype is a future integration target. This phase is UI only.

## Implementation instructions for Codex
- Read AGENTS.md and existing project conventions before changes.
- Start a new branch named sina/demo-player-ui, following repository branch rules.
- Implement only Phase 1, in small independently reviewable steps. Mark completed tasks here and report changes. Do not merge without approval.
- Reuse existing components, theme, routing, localization and responsive conventions. Keep Jalali date conventions where relevant.
- Use explicitly identified mock data and a replaceable viewport placeholder. Do not integrate the prototype, add backend endpoints, change database schemas, parse demos or implement actual playback.
- Future phases are architectural context, not authorization to implement.
- Run relevant lightweight build/type checks; visual acceptance belongs to the user. Avoid unnecessary browser/computer-use tests.

## Phase 1 — UI implementation (current scope)
- [ ] DMP-UI-01 — Inspect existing UI, routes, tournament banner and Tactical Map. Inspect prototype structure if available; report missing prototype location rather than guessing.
- [ ] DMP-UI-02 — Create a reusable standalone Demo Player page and route, with back navigation.
- [ ] DMP-UI-03 — Design a replaceable spectator viewport, matching CSS spectator mode visually.
- [ ] DMP-UI-04 — Design timeline, elapsed/total time, play/pause, seek, previous/next, speed, volume and fullscreen controls. Mock or disable unsupported actions; never imply real playback.
- [ ] DMP-UI-05 — Design spectator HUD: teams, score, round, timer, player lists, selected player and camera-mode controls using mock data.
- [ ] DMP-UI-06 — Add a play-icon button to the tournament banner that navigates to the player with tournament context. Preserve existing banner actions.
- [ ] DMP-UI-07 — Add contextual play-icon action in Tactical Map only on Opening Duels tab. Bind it to the selected duel and its map/round/event identity using existing data where available. Disable when no valid duel is selected. Navigate to the same player page with that event context; actual seeking is deferred.
- [ ] DMP-UI-08 — Design a compact collapsible playback queue supporting single and multiple mock entries, current entry and empty state.
- [ ] DMP-UI-09 — Design loading, missing demo, empty selection and unavailable playback states. Avoid misleading fake playback.
- [ ] DMP-UI-10 — Responsive layout, RTL/LTR localization, accessible icon labels/tooltips, visual polish and lightweight build checks.

## Phase 2 — Actual playback functionality (deferred)
- [ ] DMP-FN-01 — Resolve and load authorized demo files.
- [ ] DMP-FN-02 — Integrate existing spectator prototype.
- [ ] DMP-FN-03 — Load map assets and player models.
- [ ] DMP-FN-04 — Implement playback clock and seeking.
- [ ] DMP-FN-05 — Synchronize recorded animations and game events.
- [ ] DMP-FN-06 — Implement spectator camera modes.
- [ ] DMP-FN-07 — Resolve report events to demo ticks.
- [ ] DMP-FN-08 — Implement segment playback, including configurable context around an event.
- [ ] DMP-FN-09 — Implement sequential playback queues.
- [ ] DMP-FN-10 — Handle transitions between demos and maps.
- [ ] DMP-FN-11 — Optimize performance and resource loading.

## Phase 3 — Feature ideas (backlog, not implementation scope)
- DMP-IDEA-01 — Watch an entire tournament.
- DMP-IDEA-02 — Watch a specific map.
- DMP-IDEA-03 — Watch a specific opening duel.
- DMP-IDEA-04 — Watch all kills by a selected player.
- DMP-IDEA-05 — Watch all clutches by a selected player.
- DMP-IDEA-06 — Watch all encounters between two players.
- DMP-IDEA-07 — Watch a specific round.
- DMP-IDEA-08 — Watch filtered highlights across tournaments.
- DMP-IDEA-09 — Create custom playback playlists.
- DMP-IDEA-10 — Share a link to a specific replay moment.

## Architectural direction
The originating feature supplies playback intent; the reusable player consumes it. Do not couple the player to tournament reports or opening-duel-specific logic.
Conceptually support full demos, single moments and ordered collections of segments, potentially spanning different maps and demos. A future segment may carry demo identity, start/end tick, optional focused player and display metadata. This is a conceptual model, not a finalized API contract.
For Phase 1, use minimal typed navigation context consistent with existing routing. Preserve source identifiers where available, including on refresh when practical. Do not invent real timestamps or event IDs. Missing context should have an explicit empty state.
Keep the viewport, playback controls, HUD and queue separable. The future engine should be replaceable without rewriting the page. Report-specific filtering and segment resolution should remain outside the generic player.
Suggested desktop layout: page header/back navigation; large spectator viewport with score/round HUD and player lists; timeline and transport controls beneath; collapsible playback queue. Adapt to existing design conventions.

## Phase 1 acceptance
Both entry points navigate to the same reusable player page. Opening duel navigation preserves the selected event identity where available. UI is visually coherent with the application and handles missing context gracefully. Controls do not falsely claim real playback. No actual playback engine, demo processing or backend functionality is added. User performs visual review before moving to Phase 2.
