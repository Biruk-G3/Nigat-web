# Nigat Pro Roadmap: Subscription Control, Phone Remote & Developer Power-Pack

A three-phase expansion adding cloud-managed 7-day trials and Pro subscriptions via an online Admin Dashboard, a QR-paired Wi-Fi Phone Remote, and a dedicated Developer Power-Pack tailored for programmers and tech professionals—while keeping Nigat fast, local-first, and synced between the Windows desktop notch and the interactive web companion.

## User Review & Critical Decisions

> [!IMPORTANT]
> Your confirmed product decisions from discovery are locked into this roadmap. Review the three-phase rollout below before approving execution. **Note:** Starting Phase 1 will prompt you once to approve provisioning **Firebase Authentication & Firestore** so your online Admin Dashboard and desktop license sync can operate securely.

- **Confirmed Decision 1 — Zero-Login Trial + Online Admin Dashboard**: Users install and start their 7-day trial immediately with zero signup friction using an anonymous hardware-derived Device ID; your online Admin Dashboard tracks active trials, grants or extends Pro subscriptions, and revokes keys remotely.
- **Confirmed Decision 2 — Freemium Fallback After Day 7**: When a trial or subscription expires, the notch stays functional for core **Clock** and **Ethiopian Calendar** (plus local data export) while Pro panels display a clean upgrade prompt instead of locking the entire bar.
- **Confirmed Decision 3 — Phone Remote + Full Developer Power-Pack**: Includes the Wi-Fi QR Phone Remote paired with all four developer tools: Localhost Port Watcher, Offline Dev Micro-Tools (JWT/JSON/Base64/UUID/Timestamps), Screen-Share Privacy Shield, and One-Click Workspace/Terminal Macros.
- **Recommended Default — Subscription Cadence & Offline Grace**: Pro licenses support monthly/yearly expiry timestamps alongside lifetime keys, backed by a 72-hour offline grace window so traveling developers never lose access during brief disconnects.

---

## 1. Overview & Core Concept

- **What It Does**: Evolves Nigat from an offline desktop utility bar into a commercially manageable Pro developer tool with remote phone control and cloud subscription governance, delivered cleanly across three incremental phases:
  - **Phase 1 — Subscription Control, Freemium Gating & Admin Dashboard**: Replaces manual-only license issuance with live device trial tracking, expiring subscription validation, Freemium fallback behavior, and a secured Admin web view for subscriber management.
  - **Phase 2 — QR-Code Wi-Fi Phone Remote**: Turns any smartphone browser on the same Wi-Fi network into a low-latency touch remote for media playback, system volume, Pomodoro timers, workspace macros, quick-note capture, and privacy shield toggling—with zero mobile app installation required.
  - **Phase 3 — Developer Power-Pack & Parity Sync**: Adds a Localhost Port Watcher, Offline Dev Micro-Tools (JWT decoder, JSON formatter, Base64, UUID v4, Unix/Ethiopian timestamp converter), Screen-Share Privacy Shield, and One-Click Dev Macros across both the Windows notch and the web simulator + standalone installer bundle.
- **Target Audience / Persona**: Software engineers, systems administrators, founders, and Ethiopian tech professionals working across dual monitors, terminal sessions, local dev servers, and live screen-sharing calls.
- **Key Value**: Removes friction from trial onboarding, protects recurring revenue with centralized subscription control, keeps the phone seamlessly connected to desktop workflows over LAN, and puts high-frequency engineering utilities a hover away at the top of the screen.

---

## 2. User Experience & Visual Design

### Key User Flows

1. **Trial Start to Freemium or Pro (Phase 1)**
   - **Day 1 Launch**: User installs Nigat and opens it immediately without creating an account. Nigat registers an anonymized Device ID (`nigat-dev-...`), machine fingerprint, and trial start timestamp silently when online, while storing a signed local trial anchor.
   - **Day 1–7 Experience**: Top status displays remaining trial days (e.g., `Trial · 5d left`). All Pro panels, Phone Remote, and Developer Power-Pack features are unlocked.
   - **Day 8+ Freemium Fallback**: If unsubscribed, the notch transitions cleanly to `Free Tier`. Home Clock, Ethiopian Calendar, Settings, Data Export, and License activation remain interactive; clicking any Pro tab opens a compact inline upgrade card showing Device ID, subscription status, Telegram support contact, and a one-click key/status sync button.
   - **Admin Control Loop**: You sign into the web **Admin** tab via Google Sign-In, inspect live device check-ins filtered by `Trial`, `Pro`, `Expiring Soon`, `Expired`, or `Revoked`, assign a 30-day / 365-day / Lifetime Pro subscription (and optionally mint an offline backup `NIGAT-...` key), and Nigat syncs the entitlement automatically on launch and periodic heartbeat.

2. **QR-Code Phone Remote Pairing & Touch Control (Phase 2)**
   - **Desktop Initiation**: User opens the new **Remote** panel inside the notch, toggles **Phone Remote Server** ON, and sees a high-contrast QR code alongside a local LAN address and a rotating 6-digit pairing PIN.
   - **Phone Connection**: User scans the QR code with their smartphone camera, opening the mobile-optimized Nigat Remote web interface directly from the PC over local Wi-Fi. Entering or auto-verifying the QR pairing token binds a short-lived session token.
   - **Live Remote Control**: From the phone's thumb-reachable controls, the user pauses/skips music, drags master volume, starts/pauses Pomodoro timers, fires dev workspace macros, sends quick text/links straight into Nigat Notes or Clipboard, or hits the panic **Privacy Shield** switch before sharing their screen.

3. **Developer Power-Pack Workflows (Phase 3)**
   - **Port Watcher**: Opening the **Ports** tab scans active listening TCP ports (highlighting common dev ports such as `3000`, `5173`, `5000`, `8000`, `5432`, `6379`) with process name, PID, protocol, and a single-click `Kill` action with inline confirmation.
   - **Dev Micro-Tools**: Opening the **Dev Tools** tab gives instant offline tabs for inspecting JWT headers/claims/expiry, pretty-printing or minifying JSON, encoding/decoding Base64, generating UUID v4 batches, and converting Unix epoch timestamps simultaneously to UTC and Ethiopian Calendar dates.
   - **Screen-Share Privacy Shield**: Pressing the global hotkey, notch header toggle, or Phone Remote toggle immediately enables Privacy Shield—blurring or masking sensitive text across Notes, Clipboard history, and Meeting/Reminder previews while lighting an amber/crimson shield indicator in the collapsed pill.
   - **Workspace & Terminal Macros**: Opening **Macros** lets developers run customizable 1-click actions (open VS Code + folder, launch PowerShell/WSL in project root, start local dev servers, hit local webhook URLs, or open key docs) directly from the notch or Phone Remote.

### Visual Identity & Theme

- **Aesthetic Direction**: Refined technical hardware minimalism—obsidian matte surfaces paired with Nigat's signature warm Dawn Gold (`#FFB020`) and crisp status accents, honoring all five selectable Nigat themes (`Obsidian Gold`, `Emerald`, `Sapphire`, `Crimson`, `Mocha`) on desktop while applying structured high-density data design to the web Admin Console.
- **Color Palette & Mood**:
  - *Desktop & Notch Surfaces*: Deep obsidian (`#0B0C0E` / `#1C1C1E`), crisp off-white primary text (`#F5F5F7`), muted slate (`#8E8E93`), semantic active green (`#1FA45B`), amber warning (`#FFB020`), and destructive crimson (`#E5484D`).
  - *Admin Dashboard*: Single-elevation flat dark cards (`#111317`) with hairline `1px` borders (`border-white/10`), tabular numeric badges, and strict semantic state pills (`Active`, `Trial`, `Grace`, `Expired`, `Revoked`).
- **Typography & Hierarchy**:
  - *Web Admin & Phone Remote*: `Plus Jakarta Sans` for headings and navigation paired with `JetBrains Mono` (`tabular-nums`) for Device IDs, countdowns, port numbers, JWT payloads, and license expiration dates to prevent layout jitter.
  - *Desktop Notch*: High-legibility Segoe UI / Ethiopic fallback with monospaced numeric readouts for live timers, PIDs, and port statuses.
- **Component Styling & Layout**:
  - *Web Companion Top Bar*: Maintains the strict 3-zone header contract (`Brand` | `Simulator · Solution · Checklist · Admin` | `Download Setup`), avoiding nested card clutter and keeping every data table clean with `36px–44px` compact rows, populated/empty/loading states, and live search + status filters.
  - *Phone Remote Mobile Surface*: Responsive touch-first ergonomics (`44x44px` minimum hitboxes, bottom thumb-zone tab navigation across **Controls**, **Timers**, **Send**, and **Macros**, sticky bottom action bar, and expandable full-width layout on larger screens) while capping sticky chrome under 15% of viewport height.

### Interactive Feedback & Motion

- Immediate optimistic visual feedback on Phone Remote taps with live WebSocket/polling confirmation badges (`Synced to PC`).
- Smooth spring expansion/collapse on the Windows notch with clear lock/freemium banners when a non-Pro user previews a gated tab.
- Non-blocking inline confirmation drawers for destructive actions (`Kill Port PID`, `Revoke Subscription`, `Disconnect Phone`) rather than modal alert interruptions.
- Instant toast/status confirmation when copying generated UUIDs, decoded JWT claims, or newly issued license keys.

---

## 3. Key Product Decisions & Trade-Offs

- **Decision 1 — Zero-Login Device-Bound Trial + Cloud Admin Sync vs. Mandatory Email/Password Registration**
  - *Chosen Approach*: Start the 7-day trial automatically on first run tied to a hashed Windows hardware Device ID, synced with Firestore when internet is available, and controlled from the web Admin Dashboard.
  - *Why*: Programmers dislike forced account creation before trying a lightweight desktop bar. Zero-login maximizes first-minute adoption while still giving you full visibility and remote control over every trial and paid device.
  - *Alternatives Considered*: Mandatory email/password signup before launch (high drop-off); purely offline keys only (no visibility into active trials or monthly churn).

- **Decision 2 — Freemium Fallback (Clock & Ethiopian Calendar Free) vs. Full Notch Lockout**
  - *Chosen Approach*: Keep Home Clock, Ethiopian Calendar, Settings, and local Notes/Data Export accessible forever after Day 7, gating Pro workflows (Timers multi-stack, Downloads shelf, Clipboard, Phone Remote, Developer Power-Pack) behind active Trial or Pro status.
  - *Why*: Users keep Nigat pinned at the top of their screen every day as their Ethiopian Calendar & Clock utility, creating natural organic upgrade conversion rather than immediate uninstalls on Day 8.
  - *Alternatives Considered*: Complete notch collapse after trial expiry (causes users to uninstall before considering upgrading).

- **Decision 3 — Expiring Subscriptions (`expiresAtUtc`) + 72-Hour Offline Grace Window**
  - *Chosen Approach*: Upgrade the ECDSA P-256 token payload and Firestore subscription record to carry an explicit expiration timestamp (`null` for Lifetime, ISO date for Monthly/Annual), with a cached 72-hour offline grace buffer if a Pro device is temporarily offline at renewal check time.
  - *Why*: Prevents locking out traveling developers on flights or unstable Wi-Fi while ensuring canceled or expired monthly users cleanly transition to Freemium after the grace period.
  - *Alternatives Considered*: Strict online check on every launch (breaks offline reliability); non-expiring tokens only (cannot enforce monthly billing).

- **Decision 4 — User-Space TCP LAN Server + QR Token Pairing vs. Admin-Elevated `HttpListener` or Cloud Relay**
  - *Chosen Approach*: Embed a lightweight user-space TCP HTTP/WebSocket server inside Nigat listening on the local Wi-Fi interface with a QR-encoded ephemeral bearer token and 6-digit PIN—requiring zero Administrator elevation or external cloud relay.
  - *Why*: Windows blocks standard users from binding `HttpListener` wildcard URLs without admin `netsh` rules. A raw TCP socket listener runs cleanly inside standard single-file `.exe` permissions, keeps all PC keystrokes/notes private on the user's LAN, and responds in under 15ms.
  - *Alternatives Considered*: Cloud WebSocket relay for phone control (adds server latency, bandwidth cost, and privacy risk for local files/clipboard).

---

## 4. Technical Architecture & Data Strategy *(Technical Reference)*

### System Architecture & Phased Flow

```
┌──────────────────────────────────────────────────────────────────────────────┐
│                        NIGAT ECOSYSTEM ARCHITECTURE                          │
└──────────────────────────────────────────────────────────────────────────────┘

  ┌───────────────────────────┐            ┌────────────────────────────────┐
  │   PHASE 1: CLOUD & ADMIN  │            │    PHASE 1: DESKTOP CLIENT     │
  │                           │  HTTPS /   │                                │
  │  Web Admin Console        │  REST Sync │  Device ID + Trial Anchor      │
  │  (Google Auth Allowlist)  │◄──────────►│  Expiring ECDSA + Cloud State  │
  │           │               │            │  Freemium Feature Gate Engine  │
  │           ▼               │            └───────────────┬────────────────┘
  │  Firestore Security Rules │                            │
  │  - devices / trials       │                            ▼
  │  - subscriptions          │            ┌────────────────────────────────┐
  │  - license_grants         │            │   PHASE 2: LAN PHONE REMOTE    │
  │  - admin_audit            │  LAN Wi-Fi │                                │
  └───────────────────────────┘  HTTP + WS │  User-Space TCP Socket Server  │
                                ◄─────────►│  QR Code + Rotating 6-Digit PIN│
  ┌───────────────────────────┐  Sub-15ms  │  Mobile Touch Remote SPA       │
  │  SMARTPHONE BROWSER       │            └───────────────┬────────────────┘
  │  - Media & System Volume  │                            │
  │  - Pomodoro & Stopwatch   │                            ▼
  │  - Quick Note / Clipboard │            ┌────────────────────────────────┐
  │  - Macro & Shield Trigger │            │   PHASE 3: DEV POWER-PACK      │
  └───────────────────────────┘            │                                │
                                           │  - Localhost Port Watcher/Kill │
                                           │  - Offline JWT/JSON/B64/UUID/Ts│
                                           │  - Screen-Share Privacy Shield │
                                           │  - Workspace & Terminal Macros │
                                           └────────────────────────────────┘
```

### Data Model & State

- **Device & Trial Entity (`devices/{deviceId}`)**: Tracks anonymized `deviceId`, hashed machine fingerprint, app version, `trialStartedAt`, `lastSeenAt`, `clockTamperFlag`, and optional user-entered label/note. Protected so devices can register/heartbeat their own ID without reading other devices' records.
- **Subscription & Entitlement Entity (`subscriptions/{deviceId}`)**: Admin-governed source of truth storing `tier` (`trial` | `free` | `pro_monthly` | `pro_annual` | `pro_lifetime`), `status` (`active` | `grace` | `expired` | `revoked`), `expiresAt`, `offlineLicenseId`, and `updatedByAdminAt`.
- **Admin Audit Log (`adminActions/{actionId}`)**: Immutable record of plan grants, extensions, revocations, and manual key generations executed inside the Admin Dashboard.
- **Phone Remote Session State (In-Memory LAN State)**: Holds ephemeral pairing secret, 6-digit PIN, connected mobile device label, active rate limiter, and an allowlisted command dispatcher mapping remote actions strictly to safe Nigat capabilities (never arbitrary remote shell execution).
- **Developer Power-Pack Local State**: Stores saved Workspace Macros (name, command preset/folder path, icon) in encrypted/local user settings alongside transient live snapshots for listening TCP ports and Privacy Shield mask state.

### Interactive Component & State Mapping

- **Feature Gate Evaluator**: Combines local DPAPI/registry license & trial proof with cached Firestore subscription status -> resolves `EffectiveTier` (`Trial`, `Pro`, `Freemium`, `Grace`) -> unlocks all panels or switches gated tabs into a clean Freemium preview banner with Sync & Upgrade actions.
- **Admin Console Grid & Inspector**: Authenticates admin via Google Sign-In verified against Firestore admin rules -> streams device & subscription documents -> provides live search by Device ID/Buyer, status filter tabs, 1-click actions (`Grant 30d Pro`, `Grant 1y Pro`, `Extend Trial +7d`, `Revoke`, `Generate Offline Key`), and summary counters.
- **LAN Phone Remote Host & Mobile Web App**: Starts/stops user-space TCP listener cleanly on toggle -> renders QR code encoding LAN URL + session token -> serves responsive touch controls -> broadcasts live state updates (track info, volume, active timers, privacy shield status) back to the connected phone.
- **Developer Notch Panels**:
  - *Port Watcher*: Polls active local TCP listeners on demand or interval -> filters dev ports -> terminates chosen PID safely after confirmation.
  - *Dev Micro-Tools*: Runs pure offline client/local transforms for JWT decode (without verifying remote signatures unless key supplied), JSON format/validate, Base64 text encode/decode, UUID v4 bulk copy, and Epoch-to-UTC/Ethiopian dual conversion.
  - *Privacy Shield*: Broadcasts `IsPrivacyShieldActive` event -> immediately blurs/masks sensitive strings in Notes, Clipboard, and collapsed pill previews without deleting underlying data.
  - *Workspace Macros*: Executes user-configured local shortcuts/terminals safely with output toast feedback and exposes safe macro IDs to the Phone Remote.

### Phased Execution Roadmap

1. **Phase 1 — Subscription Control, Freemium Gating & Admin Dashboard**:
   - Provision Firebase Auth + Firestore with strict blueprint and security rules.
   - Build the authenticated **Admin** tab inside the web companion to inspect devices, control trials, grant/revoke subscriptions, and issue expiring keys.
   - Upgrade WPF Trial, License, and Feature Gate engines to support expiring tokens, Freemium Clock/Calendar fallback, and background cloud status sync.
2. **Phase 2 — QR-Code Wi-Fi Phone Remote**:
   - Implement the user-space TCP LAN HTTP/WebSocket host, rotating PIN/QR token authentication, and desktop **Remote** notch panel.
   - Build the embedded mobile touch-first remote web app (Media, Volume, Timers, Quick Capture, Macros, Privacy Shield toggle) + interactive simulator preview in the web companion.
3. **Phase 3 — Developer Power-Pack & Full Solution Parity**:
   - Build the Localhost Port Watcher, Offline Dev Micro-Tools, Screen-Share Privacy Shield, and Workspace Macros inside Nigat WPF.
   - Sync all new panels, commands, localization strings, and unit tests into the web simulator and single-file `.exe` setup bundle generator.
