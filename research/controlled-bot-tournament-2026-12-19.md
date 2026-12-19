# Controlled bot tournament acceptance

The local tournament used four bots on de_dust2, with friendly fire enabled and halftime after two scored rounds. Bravo won 3–1. The tournament ID is `e911db4a-748d-41f9-b711-07499042cc24`, the run is `aa68df72-a2d0-49e6-86d9-13409a624bb0`, and the map match is `fc693e4a-4f5d-45fd-b4e4-55991f59d992`.

The first server start failed before recording with native exception `0xc0000374`. Supported Agent recovery succeeded with two unrelated practice plugins set aside. This run does not establish the cause of the native crash. The practice plugins were restored and the temporary test plugin and arm file were removed from the game installation once the test server exited.

The test plugin staged genuine plant and defuse inputs and allowed the second bomb's timer to expire. It used SDKHooks damage for the combat sequence. The first scripted lethal inputs were reduced by armor and left the bots alive, so the round ended on time. The probe was reloaded during the same match with higher damage for the opening/trade sequence, and the next round was staged as a scored defuse. This was an assisted acceptance run rather than a repeatable unattended fixture. No production code was changed.

| Check | Native evidence | Report result |
| --- | --- | --- |
| Scored rounds | Alpha–Bravo score progression 0–1, 1–1, 1–2, 1–3 | Four eligible rounds, final score 1–3 |
| Plants | Three demo plants, by Fredo, Michael and Barzini. Fredo's round ended with `#Game_Commencing` and was ineligible. | Michael and Barzini each credited with one official plant. Fredo credited with zero. |
| Defuse | Clemenza defused in the ineligible round. Fredo defused in the final scored round. The demo has both `bomb_defused` events. | Final CT win scored. The report has no per-player defuse metric. |
| Explosion | Michael's plant ended with `#Target_Bombed` in the demo and a `bomb_exploded` event in the structured server log. | T round win scored. The report has no explosion count. |
| Friendly damage | Two attacks against teammates, 7 HP each. | Enemy damage excludes both hits. A dedicated friendly-fire total is absent. |
| Opening duel | The demo and server log agree in order on Fredo killing Clemenza, Barzini killing Fredo, then Michael killing Barzini. | Fredo has one opening kill, Clemenza one opening death, and the other bots zero attempts. Three kills and three deaths recorded. |
| Trades | The three kills share the same demo tick. Their order is visible in both sources. | The trade metric and an outside-window case were not tested. No trade count was inferred. |

Enemy HP totals agreed with the raw health deltas, capping lethal damage at the victim's remaining health. Fredo had 100, Barzini 193, Michael 193 and Clemenza 55. The scripted combat did not establish firearm accuracy. Flashes and spending were outside this run.

A separate decode of the saved demo copy reported 54 game events, zero property errors, no parser error and a clean stop marker. The demo SHA-256 was `98808DEDD6D44249203C6DB32C46C6D3268227538816C565370E3FFAD7D08F96`. The capture sidecar still rated structured telemetry incomplete. It flagged an official-phase round restart without an outcome and an extra round start after the final outcome. The report excluded the startup and trailing rounds and reconciled the four scored rounds.

An authenticated request to the tournament reprocess endpoint returned one queued map. The original revision `05fee6fc-87e5-43ed-840d-c75c8b69dfe1` and its replacement `1a321e7b-c46b-42a4-9651-39eacd9a88cc` are the only two revisions for this map. Both succeeded under `tournament-statistics-v8` with one attempt each. The report points to the new revision alone and the payload matches the original apart from revision metadata. Validation used the live report and analysis APIs. Browser rendering was not checked.

Local evidence is under `artifacts/controlled-bot-tournament`. It includes the source and independently decoded demo, a filtered native log excerpt, both report snapshots, the revision list, and the verification script and output.
