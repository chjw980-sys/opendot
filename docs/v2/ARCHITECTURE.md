# Architecture

## Environment-dependent choice
Phase 00 records actual OS/runtime, approved package source, installed OpenCode CLI/server/API version and capabilities. Prefer Electron + React + TypeScript only if permitted; fallback Python/PySide6 if available; reuse approved existing stack if appropriate. Do not install packages or modify credentials without permission. Shared SQLite storage and replaceable adapter contracts. If UI runtime unavailable, retain offline prototype and record blocker.

## Process boundary
UI renderer / Companion / Tray → typed IPC (allowlisted channels) → Core orchestration → policy enforcement → adapter → approved OpenCode runtime. Renderer has no direct filesystem/shell capability. Electron: contextIsolation on, nodeIntegration off, sandbox enabled where supported, restrict navigation, CSP and IPC sender/schema checks. Equivalent separation in Qt. One Core and user-scoped DB per OS identity; single-instance lock. No broad remote control.

## Module responsibilities
- Observer: first sync recent-first, durable cursor per source, event subscription or bounded polling, dedupe and exclusion. Ignore internal analysis sessions; reconcile deletions and permission changes.
- Adapter: capabilities(), listSessions(cursor), listMessages(session,cursor), subscribeEvents(), start(), resume(sessionId), stream(), cancel(). Capability flags and typed errors. Mock and live implement same contract. Only verified interfaces; no scraping or reading hidden DB unless documented and approved. 
- Memory: structured extraction, provenance, confidence, corrections, tombstones, user search.
- Context: retrieve relevant memories and approved project snippets; budgeted context; not all chats each request.
- Discovery: evidence-based recommendation with feedback, expiry and dedupe.
- Dream: idle detector, queue, checkpoint, pause/cancel, budgets, contention with foreground.
- Executor: plan → permission check → execution → verification → review. Idempotent tasks, run lock, timeout, cancellation and auditable outputs.
- Skill Manager: manifest validation, user consent, export allowlist; imported content untrusted.
- Notification: event-driven, rate-limited, quiet mode. No sensitive text in OS notification by default.
- Update: trusted manifest, signature/hash verification, backup, migration, rollback. Separate from execution.
  
## Data schema (logical)
sessions(id, source, projectId, modifiedAt, syncState); messages(sourceId, sessionId, role, time, contentRef, hash); sync_cursor(source, cursor, checkedAt); projects(id, allowedRootRef, title, status); memories(id, type, statement, confidence, confirmation, createdAt, updatedAt, deletedAt); memory_sources(memoryId, sessionId, messageId); memory_tombstones(fingerprint, scope); recommendations(id, type, evidenceRefs, title, rationale, impactEstimate, direction, risk, status, fingerprint, expiresAt); tasks(id, planVersion, state, permissionId, idempotencyKey); approvals(id, scope, expiresAt, revokedAt); runs(id, taskId, checkpoint, leaseUntil, outcome); skills(id, version, manifest); settings(key,value); audit_events(id,type,time,outcome,redactedDetails).
Prefer references/minimized derived content; raw source duplication only if explicitly allowed. Foreign keys, transactional migrations, query parameters, per-user storage, retention and deletion cascade. Never persist auth tokens in app DB.

## Task state machine
draft → awaiting_approval → queued → running → verifying → review → completed. Other terminals cancelled/failed; blocked/paused/unknown outcome for recoverable cases. No automatic repeat after uncertain side effect. Lease and idempotency guard. No progress percentages without measured work units.

## Failure semantics
No session access: clearly mark historical sync unavailable; manual approved import or new sessions only. No event API: polling with visible status. No model access: Mock with synthetic data. No execution policy enforcement: disable auto-execution. No background permission: manual Dream only. PC sleeping/off: no local background work. No package signing/distribution approval: test builds only. 
No broad claims until verified on real approved environment.
