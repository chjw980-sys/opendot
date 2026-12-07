# QA & release gates

Record environment, build/version, case ID, input (synthetic), expected/actual, pass/fail/not-run, redacted evidence. UI/UX has equal release importance to engine correctness.

| ID | Acceptance test |
|---|---|
| UI-01 | 3 modes share Core state; closing workspace leaves tray only if configured; exit cancels/pauses safely |
| UI-02 | Light/Dark/System and KO/EN; 1366×768, 1920×1080, 2560×1440; 100–200% DPI |
| UI-03 | Keyboard focus, Korean IME composition, contrast, reduced motion, empty/loading/error/offline/approval |
| UI-04 | Companion drag/restoration, multi-monitor bounds, DND, no focus stealing |
| SY-01 | Consent before read; recent-first; Chat available before historical sync ends |
| SY-02 | New/edit/delete, event or polling, restart checkpoints and dedupe |
| ME-01 | Correct provenance/confidence; conflict, correction, deletion/tombstone and excluded project |
| CT-01 | Two sessions linked with evidence; existing session resume versus new session labeled |
| RE-01 | Recommendation reasons/effect/direction, accept/later/dismiss, no false savings or duplicate |
| DR-01 | Idle only, budget, foreground priority, pause, restart, no work sleep/offline |
| EX-01 | Approvals bound to plan; denied path/tool, revocation, timeout, cancel, no uncertain retry |
| EX-02 | Isolated change, diff, tests, review/rollback and audit |
| SK-01 | Skill import review, export excludes user memories and data; no auto-run |
| UP-01 | Installer and portable, data persistence, verified update/rollback, uninstall |
| SEC-01 | User isolation, output sanitization, untrusted instruction handling, no secret in export/log |

Benchmark: compare synthetic task with baseline OpenCode and OpenDot; measure time, manual steps, errors, recommendation relevance/acceptance, sync accuracy, CPU/RAM, model calls if available. Report not-run and estimates separately. Do not invent results. 
Demo: first use → recent-first sync → evidence-rich memory → link two synthetic projects → propose improvement → approve safe plan → mock or real approved execution → results → remember. Another role uses different synthetic corpus, same UI. Clearly label Mock/live. Release only with security and data-loss blockers closed and environment/policy approval. Existing historical browser tests do not prove new app functionality.
