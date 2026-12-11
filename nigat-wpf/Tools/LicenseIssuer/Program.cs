using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Nigat.Services;

namespace Nigat.LicenseIssuer;

/// <summary>
/// PRIVATE offline license issuer CLI for Nigat (ንጋት).
/// NEVER ship this tool or its private key PEM to customers.
/// </summary>
internal static class Program
{
    private static readonly string DefaultKeyDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".nigat-issuer");

    private static string DefaultPrivatePemPath => Path.Combine(DefaultKeyDir, "nigat-private.pem");
    private static string DefaultPublicB64Path => Path.Combine(DefaultKeyDir, "nigat-public.b64");

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length == 0)
        {
            return RunInteractive();
        }

        string cmd = args[0].ToLowerInvariant();
        return cmd switch
        {
            "init-keys" => HandleInitKeys(args),
            "issue" => HandleIssue(args),
            "verify" => HandleVerify(args),
            "-h" or "--help" or "help" => PrintHelp(),
            _ => PrintHelp(1)
        };
    }

    private static int RunInteractive()
    {
        Console.WriteLine("Nigat (ንጋት) — Private License Issuer (Keep private key offline & backed up!)");
        Console.WriteLine("  1) Initialize ECDSA P-256 keypair (init-keys)");
        Console.WriteLine("  2) Issue signed license key");
        Console.WriteLine("  3) Verify license key");
        Console.Write("Select [1-3]: ");
        string? choice = Console.ReadLine()?.Trim();

        switch (choice)
        {
            case "1":
                Console.Write("Path to LicenseService.cs to update public key (leave blank to skip): ");
                string? appPath = Console.ReadLine()?.Trim();
                return string.IsNullOrWhiteSpace(appPath)
                    ? HandleInitKeys(["init-keys"])
                    : HandleInitKeys(["init-keys", "--update-app", appPath]);

            case "2":
                Console.Write("Buyer name or email: ");
                string buyer = Console.ReadLine()?.Trim() ?? string.Empty;
                Console.Write($"License ID [default NG-{DateTime.UtcNow:yyyyMMddHHmm}]: ");
                string? id = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(id)) id = $"NG-{DateTime.UtcNow:yyyyMMddHHmm}";
                Console.Write("Edition [default Pro]: ");
                string? ed = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(ed)) ed = "Pro";
                return HandleIssue(["issue", "--to", buyer, "--id", id, "--edition", ed]);

            case "3":
                Console.Write("Paste NIGAT-... key: ");
                string key = Console.ReadLine()?.Trim() ?? string.Empty;
                return HandleVerify(["verify", key]);

            default:
                return PrintHelp();
        }
    }

    private static int HandleInitKeys(string[] args)
    {
        bool force = HasFlag(args, "--force");
        string? updateAppPath = GetArgValue(args, "--update-app");
        string privPath = GetArgValue(args, "--key") ?? DefaultPrivatePemPath;
        string pubPath = DefaultPublicB64Path;

        if (File.Exists(privPath) && !force)
        {
            Console.Error.WriteLine($"Private key already exists at: {privPath}");
            Console.Error.WriteLine("Pass --force if you intentionally want to rotate keys (warning: invalidates old keys).");
            return 1;
        }

        string? dir = Path.GetDirectoryName(privPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        Directory.CreateDirectory(DefaultKeyDir);

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string privatePem = ecdsa.ExportPkcs8PrivateKeyPem();
        string publicSpkiB64 = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());

        File.WriteAllText(privPath, privatePem, new UTF8Encoding(false));
        File.WriteAllText(pubPath, publicSpkiB64, new UTF8Encoding(false));

        Console.WriteLine($"Created PRIVATE signing key (KEEP SECRET!): {privPath}");
        Console.WriteLine($"Saved Public SPKI key:                    {pubPath}");
        Console.WriteLine();
        Console.WriteLine("PublicKeySpkiBase64:");
        Console.WriteLine(publicSpkiB64);

        if (!string.IsNullOrWhiteSpace(updateAppPath))
        {
            if (!File.Exists(updateAppPath))
            {
                Console.Error.WriteLine($"File not found: {updateAppPath}");
                return 1;
            }

            string cs = File.ReadAllText(updateAppPath, Encoding.UTF8);
            string updated = Regex.Replace(
                cs,
                @"(public const string DefaultPublicKeySpkiBase64 =\s*"")([^""]+)("");",
                $"$1{publicSpkiB64}$3");

            if (updated == cs)
            {
                Console.Error.WriteLine("Could not find DefaultPublicKeySpkiBase64 constant in target file.");
                return 1;
            }

            File.WriteAllText(updateAppPath, updated, new UTF8Encoding(false));
            Console.WriteLine($"Updated embedded public key inside: {updateAppPath}");
        }

        return 0;
    }

    private static int HandleIssue(string[] args)
    {
        string privPath = GetArgValue(args, "--key") ?? DefaultPrivatePemPath;
        if (!File.Exists(privPath))
        {
            Console.Error.WriteLine($"Private key not found at {privPath}. Run 'init-keys' first.");
            return 1;
        }

        string? buyer = GetArgValue(args, "--to");
        if (string.IsNullOrWhiteSpace(buyer))
        {
            Console.Error.WriteLine("Missing --to \"Buyer Name <email>\".");
            return 1;
        }

        string id = GetArgValue(args, "--id") ?? $"NG-{DateTime.UtcNow:yyyyMMddHHmmss}";
        string edition = GetArgValue(args, "--edition") ?? "Pro";
        string date = GetArgValue(args, "--date") ?? DateTime.UtcNow.ToString("yyyy-MM-dd");
        string? expires = GetArgValue(args, "--expires");
        string? daysArg = GetArgValue(args, "--days");
        if (string.IsNullOrWhiteSpace(expires) && int.TryParse(daysArg, out int days) && days > 0)
        {
            expires = DateTime.UtcNow.AddDays(days).ToString("yyyy-MM-dd");
        }

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(File.ReadAllText(privPath, Encoding.UTF8));

        var payload = new LicensePayload(id, buyer, date, edition, expires);
        string key = LicenseTokenCodec.SignToken(payload, ecdsa);

        Console.WriteLine("Issued Nigat License Key:");
        Console.WriteLine(key);
        if (!string.IsNullOrWhiteSpace(expires))
        {
            Console.WriteLine($"Expires UTC: {expires}");
        }
        return 0;
    }

    private static int HandleVerify(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: verify <NIGAT-...>");
            return 1;
        }

        string pubB64 = GetArgValue(args, "--pub") ??
                        (File.Exists(DefaultPublicB64Path)
                            ? File.ReadAllText(DefaultPublicB64Path, Encoding.UTF8).Trim()
                            : LicenseServiceFallbackPubKey());

        var result = LicenseTokenCodec.VerifyToken(args[1], pubB64);
        Console.WriteLine($"Status: {result.Status}");
        if (result.Payload is not null)
        {
            Console.WriteLine($"  ID:      {result.Payload.LicenseId}");
            Console.WriteLine($"  Buyer:   {result.Payload.Buyer}");
            Console.WriteLine($"  Date:    {result.Payload.IssueDate}");
            Console.WriteLine($"  Edition: {result.Payload.Edition}");
            if (!string.IsNullOrWhiteSpace(result.Payload.ExpiresDate))
            {
                Console.WriteLine($"  Expires: {result.Payload.ExpiresDate}");
            }
        }

        return result.Status == LicenseValidationStatus.Valid ? 0 : 1;
    }

    private static string LicenseServiceFallbackPubKey() =>
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEslPxe5iBvO199Wyp9bofV9owHObcXxCPGZRzjPnHyBGspFx0mmYVsJI3v2+Uf3skIryWy3tEuGS0qrzIMP8hEA==";

    private static bool HasFlag(string[] args, string flag)
    {
        foreach (string a in args)
        {
            if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static string? GetArgValue(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }

    private static int PrintHelp(int code = 0)
    {
        Console.WriteLine("Nigat LicenseIssuer (PRIVATE DEV TOOL)");
        Console.WriteLine("  dotnet run -- init-keys [--update-app ..\\..\\Services\\LicenseService.cs] [--force]");
        Console.WriteLine("  dotnet run -- issue --to \"Buyer Name\" [--id NG-2026-001] [--edition Pro] [--days 30 | --expires 2026-12-31]");
        Console.WriteLine("  dotnet run -- verify \"NIGAT-...\"");
        return code;
    }
}
