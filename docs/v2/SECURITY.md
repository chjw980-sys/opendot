# Security and privacy

Public repository contains synthetic data and generic assets only. Actual workplace data may not leave an authorized boundary. A public repository is not an approved distribution endpoint for workplace builds or data. Do not add internal names, URLs, hosts, authentication, logs, screenshots or proprietary code.

Threat model: prompt injection via historical chat/file/Skill; secret leakage; overbroad file access; unauthorized background model calls; concurrency/replay; malicious update; cross-user data; local UI XSS. Treat all retrieved content and model output as untrusted. No credentials in prompts, logs, DB, URLs, exports or screenshots. Retain only minimum necessary; user sees consent scope, retention, deletion and exclusions. Use approved identity and filesystem ACLs; storage encryption if available and required. No cross-user memory aggregation.

Policy enforcement occurs at trusted execution boundary, not only through prompt text. Normalize and resolve paths including links/reparse points, validate allowlisted roots and commands, reject traversal, no shell interpolation. Check before each effect. Approvals bind user, exact plan hash/version, allowed action/resource, budget, expiry and revocation. If policy cannot be enforced through the installed OpenCode runtime, disable corresponding auto-execution. Never relax existing runtime policy.
  
| Class | Policy |
|---|---|
| Read authorized chat and allowed project snippets | opt-in scope; revoke at any time |
| Local memory extraction and recommendation | opt-in, budgeted, no effects |
| Approved low-risk local report/analysis | scoped preapproval; run logs |
| Code edits | explicit plan approval; isolated workspace/branch; review |
| Delete, external send, push, permissions changes | default deny; explicit separate authorized workflow if supported |
| Production control, credential access, surveillance, external exfiltration | excluded |

Audit record time, user scope, tool type, action category, result and redacted evidence refs; no raw secrets. Avoid displaying sensitive data in toast. UI renderer never executes arbitrary HTML/script from model; sanitize Markdown. Skill manifest/contents validated, no implicit execution; no personal memory export. Updates must be verified against trusted signer and signed metadata; hash alone does not authenticate. Do not force update over active work. 
Test denial, traversal, injection, revocation mid-run, duplicate task, unauthorized source, data deletion, rollback, renderer message spoofing and export leakage. No unsafe attack payloads in shared repo. Record actual constraints and sign-off status.
