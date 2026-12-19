# Controlled bot reporting acceptance

The second controlled tournament ran four scored Dust II rounds with Fredo, Michael, Clemenza and Barzini. Bravo won 3–1. Tournament `c415805b-5b80-4a53-bd18-7c34093f3752`, run `66e29548-3901-4fb1-acad-f84a634970dd`, map match `995beb87-082a-48c1-9a1b-17d8b5f6bd87`.

The stage plugin exercised a genuine defuse during startup, a scored explosion, two scripted combat sequences, and an official defuse. It used the real game actions for bomb objectives and SDKHooks damage for the combat sequences. The test server stopped, the temporary plugin and arm file were removed, and the unrelated practice plugins were restored.

| Metric | Captured evidence and report result |
| --- | --- |
| Defuses | Barzini's startup defuse ended in `Game_Commencing`. Michael defused in the final scored round and the v9 report credited him once. |
| Friendly fire | Barzini dealt 5 effective HP to Clemenza. The v9 report shows 5 for Barzini and zero for the other bots. |
| Trades | The first reply at 4.005 seconds counted and the first reply at 7.005 seconds did not. The follow-up kills in both sequences were immediate trades. Fredo has 2 trades, Clemenza 1, Michael and Barzini 0. |
| Flash throws | The staged attack input fired the bot's active MP5. No official flash throw was verified in this match. The new counter passed the focused recorded-event regression, including an excluded paused throw. |
| Spending | The test probe observed two attempted buys at a balance of $50 with zero debit each. Production reporting still lacks confirmed debit collection. |
| Accuracy | The capture combines real fire with SDKHooks damage and fails the shot-to-damage reconciliation. It remains incomplete. |

Trade kills use corroborated death order within the same official round and a five-second window measured in demo playback time. Friendly fire uses effective teammate HP damage, excluding self damage. Defuses require an eligible CT defuse outcome and matching defuser identities in the demo and log. Flash throws use official player-attributed weapon-fire records in a continuous capture and require positive coverage evidence before showing counts for the map.

The v8 initial revision `bf8ca0bb-83a3-4794-8508-613b88d02d14` was preserved. Reprocessing created one successful v9 revision `21ec26a5-894a-4665-873f-49996446ca24`. The updated worker was run independently of the active Web and Agent sessions.

Reprocessed the original controlled match and both Silent Watchtower maps under v9. Fredo's four map rows now total 1 defuse, 7 friendly-fire HP and 3 trade kills. Silent Watchtower's two accuracy rows still total 47 hits on 94 shots. Both controlled maps have incomplete accuracy, so strict career accuracy is unavailable. The active Web process must load the updated contract to expose the new fields. Live browser rendering was not verified.

Local test source and raw event excerpt are in `artifacts/controlled-bot-reporting`. The persisted-report check is `artifacts/controlled-bot-reporting/verify.mjs`, and the v9 report snapshots are in `artifacts/controlled-bot-reporting-v9`, `artifacts/controlled-bot-capture-backfill-v9`, and `artifacts/silent-watchtower-backfill-v9`.
