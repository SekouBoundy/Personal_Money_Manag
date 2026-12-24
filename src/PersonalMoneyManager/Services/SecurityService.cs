using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using PersonalMoneyManager.Data;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Services;

public class SecurityService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;
    private const string LockEnabledKey = "LockEnabled";
    private const string PinHashKey = "PinHash";

    public static string HashPin(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPin(string pin, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;

        var salt = Convert.FromBase64String(parts[0]);
        var expectedHash = Convert.FromBase64String(parts[1]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
    }

    public async Task<bool> IsLockEnabledAsync()
    {
        await using var db = AppDbContext.Create();
        var enabled = await db.Settings.FindAsync(LockEnabledKey);
        var hash = await db.Settings.FindAsync(PinHashKey);
        return string.Equals(enabled?.Value, "true", StringComparison.OrdinalIgnoreCase)
               && !string.IsNullOrWhiteSpace(hash?.Value);
    }

    public async Task<bool> VerifyStoredPinAsync(string pin)
    {
        await using var db = AppDbContext.Create();
        var hash = await db.Settings.FindAsync(PinHashKey);
        if (string.IsNullOrWhiteSpace(hash?.Value)) return true;
        return VerifyPin(pin, hash.Value);
    }

    public async Task SetPinAsync(string pin)
    {
        await using var db = AppDbContext.Create();
        var hashValue = HashPin(pin);
        await UpsertSettingAsync(db, PinHashKey, hashValue);
        await UpsertSettingAsync(db, LockEnabledKey, "true");
        await db.SaveChangesAsync();
    }

    public async Task DisableLockAsync()
    {
        await using var db = AppDbContext.Create();
        await UpsertSettingAsync(db, LockEnabledKey, "false");
        await UpsertSettingAsync(db, PinHashKey, string.Empty);
        await db.SaveChangesAsync();
    }

    private static async Task UpsertSettingAsync(AppDbContext db, string key, string value)
    {
        var setting = await db.Settings.FindAsync(key);
        if (setting is null)
            db.Settings.Add(new Setting { Key = key, Value = value });
        else
            setting.Value = value;
    }
}
