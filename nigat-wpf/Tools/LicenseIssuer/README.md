# Nigat LicenseIssuer (Private Developer Tool)

> **CRITICAL:** Keep this folder and `%USERPROFILE%\.nigat-issuer\nigat-private.pem` strictly private. **Never ship this tool or the private key to customers.**

## 1. Generate & Back Up Your Signing Keypair

```powershell
cd nigat-wpf\Tools\LicenseIssuer
dotnet run -- init-keys --update-app ..\..\Services\LicenseService.cs
```

- Creates `%USERPROFILE%\.nigat-issuer\nigat-private.pem` (ECDSA NIST P-256 private signing key)
- Updates `DefaultPublicKeySpkiBase64` inside `nigat-wpf\Services\LicenseService.cs`
- **Back up `nigat-private.pem` immediately** to encrypted offline storage (e.g. password manager / encrypted USB). If lost, no new keys can be issued for existing builds; if leaked, keys can be forged.

## 2. Issue a License After Local Payment (Telebirr / CBE Birr / Bank Transfer)

```powershell
dotnet run -- issue --to "Abebe Bikila <abebe@example.et>" --id "NG-2026-0001" --edition "Pro"
```

Send the resulting `NIGAT-XXXX-XXXX-...` token to the buyer via Telegram or email.

## 3. Verify Any Token Offline

```powershell
dotnet run -- verify "NIGAT-..."
```
