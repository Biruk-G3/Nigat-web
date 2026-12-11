# Nigat Firestore Security Specification (Phase 0 TDD)

## 1. Data Invariants
1. `devices/{deviceId}` documents MUST use `nigat-[a-zA-Z0-9_-]{8,58}` IDs, contain zero PII (no emails, phones, or addresses), and preserve immutable `deviceId`, `machineHash`, and `trialStartedAt` after initial creation unless updated by a verified Admin.
2. `subscriptions/{deviceId}` documents can ONLY be listed, created, updated, or deleted by verified Admins (`kyeabkiya@gmail.com` with `email_verified == true` or document presence in `/admins/{uid}`). Unauthenticated or standard callers may only `get` a single exact `deviceId` document and may NEVER list all subscriptions.
3. `adminActions/{actionId}` is strictly append-only (`create` by verified Admin with `actorUid == request.auth.uid` and `createdAt == request.time`; `update` and `delete` always denied).
4. `admins/{uid}` is strictly Admin-managed; self-promotion is impossible.

## 2. Dirty Dozen Attack Payloads (All Must Fail with PERMISSION_DENIED)
1. Unauthenticated `list` on `/devices` (scraping all device IDs).
2. Unauthenticated `list` on `/subscriptions` (scraping all buyers/subscribers).
3. Unauthenticated `create` or `update` on `/subscriptions/nigat-testdevice01` (self-granting Pro).
4. Non-admin authenticated user attempting `create` on `/admins/{uid}` (privilege escalation).
5. Admin spoofing with `email: "kyeabkiya@gmail.com"` and `email_verified: false`.
6. Desktop client attempting `update` on `/devices/{deviceId}` to push `trialStartedAt` forward (infinite trial reset).
7. Shadow key injection (`isProOverride: true`) on `/devices/{deviceId}` creation.
8. Oversized 1MB `label` string on `/devices/{deviceId}` (Denial of Wallet).
9. Invalid path ID poisoning (`../../admins/evil`) on `/devices/{deviceId}`.
10. Modifying `adminActions/{actionId}` after creation (tampering audit history).
11. `delete` on `/devices/{deviceId}` by non-admin caller.
12. `create` on `/subscriptions/{deviceId}` with mismatched `deviceId` field vs path ID.
