# Manual match telemetry ingestion architecture

Status: proposed design, Step 16, 2026-12-08. Depends on match-telemetry-domain-design.md and research checkpoint f97f840. No production implementation authorized by this document.

## 1. Entry point and scope

First end-to-end feature: an administrator uploads an existing CS:S demo with optional matching native logs and live telemetry, sees validation and draft statistics, and explicitly associates/publishes a verified official result. A demo-only import is useful for replay and supported analytics; never invent missing shots, exact purchases or damage. No separate processor service. Use existing ASP.NET Core MVC, Wolverine, PostgreSQL, EF Core, MinIO, Orval and same-origin Identity cookie/CSRF. Agent later uses the same artifact/manifest and processing workflow, not necessarily the same authentication mechanism.

Current code inspection: AddApplication configures Wolverine discovery only; durable message persistence is not configured. Aspire supplies MinIO endpoint/credentials but no application object-storage adapter or package is present. Add these only during implementation, versions centralized, confirm Wolverine transactional integration on PostgreSQL. Do not claim existing durability.

## 2. Staging and associations

Use an independent MatchImport staging aggregate (Guid Id, creator user ID, optional intended MapMatchId/AttemptId, concurrency version, state, created/updated UTC date/time pairs). This permits a standalone demo without inventing a tournament. Upload files as staged artifacts; each has server-generated ID/key, role, ordinal, expected/verified size and SHA256, state. Associate with a real attempt only through authorized validation and roster/phase evidence. After finalization manifest and verified objects immutable; correcting source evidence creates new import/capture linked to the prior one. Reprocessing same evidence creates/reuses an analysis revision, not another match. Standalone drafts do not contribute to player rankings.

Import states: Uploading -> Ready -> Submitted -> Closed; Abandoned allowed before submission. Artifact states: Expected -> Receiving -> Verified or Rejected. Processing states: Pending -> Processing -> Succeeded or Failed; retries track attempt count, error code and next retry separately. Capture integrity Complete/Partial/Invalid independent of processing. Publication Draft/Accepted/Superseded independent of both. Closing upload session is not match completion.

## 3. Capture manifest version 1 (proposed)

Client supplies capture UUID, optional tournament/map/attempt references, declared game build/protocol/map, capture mode (Manual or Agent), clock description, artifact descriptors and optional phase/identity evidence. Server adds authenticated origin, verified artifact hashes and validation results. Treat client declarations as claims, not authoritative facts. Descriptor: role (Demo, NativeLog, LiveTelemetry, PhaseManifest), ordinal, bytes, sha256 lowercase hex, media type. Exactly one demo initially; multiple rotated logs ordered by ordinal; optional observer and phase data. Reject duplicate roles/ordinals except explicitly multi-file roles. Missing optional sources recorded with reasons. No user-controlled object paths or executable paths.

Manifest example (illustrative, not a validated upload):
    schemaVersion: 1
    captureId: client-generated UUID
    mode: Manual
    game: cstrike
    map: de_dust2
    build: 11003710
    demoProtocol: 3
    networkProtocol: 24
    artifacts: [{ role: Demo, ordinal: 0, bytes: 384951, sha256: actual-64-hex-digest }]
    phaseEvidence: null
    rosterEvidence: null

Canonical fingerprint computed server-side over versioned deterministic serialization of verified role/ordinal/hash/length and normalized analysis-relevant metadata, including intended attempt and verified phase/roster mapping where applicable. Exclude upload IDs, filenames and timestamps unrelated to analysis. Distinguish evidence-set fingerprint from attempt binding. Hash does not establish authenticity. Same demo with new logs is distinct evidence, not duplicate. No cross-user existence disclosure. Document canonicalization test vectors before locking version.

## 4. Proposed API

MatchImportsController (five actions):
- POST /api/match-imports: create/resume upload session from manifest; 201 new or 200 idempotent retry.
- PUT /api/match-imports/{id}/artifacts/{artifactId}: stream one raw artifact; 200 verified/repeated same bytes, 409 mismatched reuse, 413 too large, 422 invalid.
- POST /api/match-imports/{id}/submit: seal verified manifest and durably request extraction; 202 with revision/status link, repeat returns existing result.
- GET /api/match-imports/{id}: state, artifact progress, quality, diagnostic codes and available actions.
- POST /api/match-imports/{id}/abandon: stop incomplete staging; no removal of accepted evidence.

MatchAnalysesController: GET /api/match-analyses/{id}; POST /api/match-analyses/{id}/reprocess; POST /api/match-analyses/{id}/accept. Separate authorized artifact download controller as necessary. Acceptance requires explicit target match and expected concurrency version. Details/paged timeline endpoints when UI needs them. Stable operation IDs, ProblemDetails, typed contracts, explicit status metadata, regenerate Orval offline. JSON metadata requests use normal controller binding. Artifact endpoint streams request Body without IFormFile buffering; document application/octet-stream and CSRF header. Upload request is not a long-running extraction request. Initial admin-only import/reprocess/accept; add explicit permission constants and audit only with implementation approval. Read/download follows match authorization, never direct bucket access or unrestricted arbitrary ID lookup. Existing host-start discrepancy remains separate decision. Agent authentication separately specified in Step 17; do not exempt browser endpoints from CSRF.

## 5. Streaming and object storage

Application defines narrow IMatchArtifactStorage interface only when used; Infrastructure implements MinIO adapter with existing configuration. Stream to server-generated staging object or bounded private temp file, incrementally hash/count, enforce declared and actual limit, check content independently of extension. Only verified size/hash is recorded. Do not trust ETag as SHA256. Use exclusive generated object keys; don't overwrite immutable verified object. Retry same bytes returns existing verified artifact; conflicting bytes rejected. Interrupted upload remains retryable, no claim of completion. Authorize before reading stream; cancellation stops upload. Scope storage credentials to required bucket/prefix, do not log secrets or raw private data. No archive uploads initially; no ZIP extraction or unbounded gzip expansion. Finalization checks required objects exist and are verified before DB commit. PostgreSQL and MinIO are not one transaction: track staging ownership, reconcile DB/object mismatch, reclaim only expired unreferenced staging objects under explicit retention policy. No automatic deletion of accepted artifacts. Download via authorized streaming endpoint or short-lived authorized URL if later approved.

Proposed starting configurable budgets (not measured production limits): demo 256 MiB, each log/observer file 128 MiB, aggregate 512 MiB, max 32 artifacts, one extraction worker concurrently, 120 s process timeout, 512 MiB decoded output ceiling. Validate against representative LAN captures and environment disk/memory before rollout. Bound HTTP server, reverse proxy and temp storage consistently. Larger files should fail clearly or require explicit config changes, not silent truncation.

## 6. Durable processing and idempotency

Submit transaction validates manifest/ownership, creates immutable capture + Pending revision (unique capture/evidence fingerprint/extractor/schema/policy key), and records durable process command with transactional outbox. Wolverine/PostgreSQL durable inbox/outbox implementation must be verified, not assumed; no in-memory-only message as sole work record. If framework integration cannot guarantee atomic commit, use a small DB-backed pending-job record and recovery mechanism, not both parallel systems. Design target at-least-once delivery with idempotent effects. Worker claims revision by concurrency/lease; duplicate delivery no-ops when complete, active lease prevents double processing, expired lease recoverable after crash. Long native execution outside DB transaction. On successful computation upload immutable result artifact, then transactional insert of normalized rows and status update. No readers see partially written accepted result. Retrying transient object/DB/network failure bounded with backoff; permanent invalid schema/protocol rejected without endless retries. Reprocess explicit with new version key or authorized retry of failed job; never mutate accepted revision. No automatic partial publication.

## 7. Extraction pipeline and quality

Download verified objects to per-job private work directory with generated names, verify SHA256 again. Preflight demo magic HL2DEMO NUL, header length, allowed demo/network protocols and game/map; reject unsupported protocol. Validate header fields and bounds, not only magic. Invoke pinned native binary via ProcessStartInfo.ArgumentList, no shell, absolute configured executable path, least privilege, constrained filesystem/network, timeout/cancellation/process-tree cleanup, CPU/memory/output limits. Native Windows/Linux binaries need verified build and distribution, not experimental Python or Node dependencies. Existing production image runs non-root; do not introduce privileged container or Docker socket. Restrict native process access to working files and no secrets; evaluate practical OS sandbox before accepting untrusted uploads. Parse streamed/bounded versioned output, validate event/identity/round references and diagnostic counts. A zero exit code alone is insufficient. Keep safe structured errors, not raw stderr/paths exposed to browser. Persist diagnostics and partial evidence when safe. Distinguish structural complete vs source coverage vs official eligibility.

Normalize source-specific sequences and ticks, reconcile duplicates without inventing event timestamps. Identity snapshot resolution and reconnect tracking required; unresolved participants excluded from official stats. Demo-only: allow available deaths, rounds, positions and objectives, leave unsupported metrics null. Native logs add provisional effective damage, assists and combat; live telemetry adds discharge/purchase/utility. Quality gates per family, explicit coverage. Do not join unrelated captures by filename, map or same round count. Cross-source mismatch and absent official boundaries mark review required.

## 8. Publication and crash recovery

Accept command rechecks administrator authorization, map/attempt binding, locked roster, official phase boundaries, eligible round outcomes, no unresolved conflicts affecting official score, required evidence integrity and expected version. Optional missing analytics do not prevent match completion; their metrics remain unknown. Partial capture cannot auto-publish; any explicit manual official result override requires separately approved audited policy and evidence, not disguised as clean telemetry. Transaction switches current accepted analysis revision pointer and records audit entry; previous revision preserved. Update tournament lifecycle separately under existing policy. A failed or duplicate import must never create duplicate score or rating effects.

Recovery matrix: upload interrupted -> retry artifact; object written DB not committed -> reconcile staging; submit response lost -> same idempotency key returns revision; worker dies -> lease recovery; result uploaded DB fails -> retry/reconcile deterministic key; DB committed response lost -> read current state; new algorithm -> new revision; concurrent acceptance -> one wins, other 409. No cross-resource delete on ambiguous failure. Use bounded diagnostics and correlation IDs for operator visibility.

## 9. Implementation acceptance tests

1. Admin upload clean demo only, extract supported metrics, optional values null, draft never ranks.
2. Same artifact and submission repeated, same revision; different bytes conflict; additional logs create distinct evidence.
3. Wrong magic, truncated header, unsupported protocol, partial tail, property errors, malformed output, timeout, cancellation, output cap.
4. Verify all seven existing demos against expected structural classifications; six negative contract tests; compare known combat/weapon/utility/movement fixtures.
5. Native log rotation, mismatched source capture, missing optional source, duplicate event and unresolved player cases.
6. Crash at each upload/outbox/worker/result/accept boundary; concurrent duplicate submission and acceptance against real PostgreSQL and MinIO.
7. Unauthorized user, missing CSRF, cross-import artifact ID, path traversal filename, excessive size, private download, secret-free diagnostics.
8. Official map with locked roster and validated boundaries; publication only once, reprocessing preserves prior revision, accepted pointer changes atomically.
9. Windows dev and Linux production native execution; measured memory/disk/time; non-root process isolation; OpenAPI/Orval generation and HTTP integration checks.

No new code, endpoints, packages, migration or background job created in Step 16. Design approval and implementation follow the final blueprint.
