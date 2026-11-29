using System.Security.Cryptography;

namespace AutoSysAdmin.Application.Services;

internal static class EncryptedFileFormat
{
    private static ReadOnlySpan<byte> LegacyMagic => "ASAE"u8;
    private static ReadOnlySpan<byte> AuthenticatedMagic => "ASA2"u8;
    private const int MagicSize = 4;
    private const int SaltSize = 16;
    private const int BlockSize = 16;
    private const int KeySize = 32;
    private const int TagSize = 32;
    private const int HeaderSize = MagicSize + SaltSize + BlockSize;
    private const int BufferSize = 64 * 1024;

    // ASA2 uses AES-CBC plus HMAC-SHA256 over the full header and ciphertext.
    // The marker fixes the key derivation parameters and the layout.
    public static async Task EncryptAsync(string source, string destination, string password)
    {
        await using var input = File.OpenRead(source);
        var header = new byte[HeaderSize];
        AuthenticatedMagic.CopyTo(header);
        RandomNumberGenerator.Fill(header.AsSpan(MagicSize));
        var keys = DeriveKeys(password, header.AsSpan(MagicSize, SaltSize));

        try
        {
            var temporary = TemporaryPath(destination);
            var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            try
            {
                await using (output)
                {
                    await output.WriteAsync(header);
                    using var aes = CreateCipher(keys.AsSpan(0, KeySize), header.AsSpan(MagicSize + SaltSize, BlockSize));
                    await using (var crypto = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true))
                    {
                        await input.CopyToAsync(crypto);
                    }

                    var length = output.Position;
                    output.Position = 0;
                    var tag = await ReadTagAsync(output, length, keys);
                    await output.WriteAsync(tag);
                }

                File.Move(temporary, destination, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keys);
        }
    }

    public static async Task DecryptAsync(string source, string destination, string password, bool legacyFormat)
    {
        await using var input = File.OpenRead(source);
        var header = new byte[HeaderSize];
        await input.ReadExactlyAsync(header);
        var marker = header.AsSpan(0, MagicSize);
        if (legacyFormat && !marker.SequenceEqual(LegacyMagic))
            throw new InvalidDataException("Select the standard decryption mode for newer files.");
        if (!legacyFormat && !marker.SequenceEqual(AuthenticatedMagic))
            throw new InvalidDataException("Invalid authenticated file. For a trusted older file, select legacy decryption.");

        var ciphertextLength = input.Length - HeaderSize - (legacyFormat ? 0 : TagSize);
        if (ciphertextLength < BlockSize || ciphertextLength % BlockSize != 0)
            throw new InvalidDataException("Invalid AutoSysAdmin encrypted file length.");

        var salt = header.AsSpan(MagicSize, SaltSize);
        var keys = legacyFormat
            ? Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, KeySize)
            : DeriveKeys(password, salt);

        try
        {
            if (!legacyFormat)
            {
                input.Position = 0;
                var tag = await ReadTagAsync(input, HeaderSize + ciphertextLength, keys);
                var storedTag = new byte[TagSize];
                await input.ReadExactlyAsync(storedTag);
                if (!CryptographicOperations.FixedTimeEquals(tag, storedTag))
                    throw new CryptographicException("The password is incorrect or the encrypted file was modified.");
            }

            input.Position = HeaderSize;
            var temporary = TemporaryPath(destination);
            var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                await using (output)
                {
                    using var aes = CreateCipher(keys.AsSpan(0, KeySize), header.AsSpan(MagicSize + SaltSize, BlockSize));
                    await using var crypto = new CryptoStream(output, aes.CreateDecryptor(), CryptoStreamMode.Write, leaveOpen: true);
                    var buffer = new byte[BufferSize];
                    while (ciphertextLength > 0)
                    {
                        var count = (int)Math.Min(buffer.Length, ciphertextLength);
                        await input.ReadExactlyAsync(buffer.AsMemory(0, count));
                        await crypto.WriteAsync(buffer.AsMemory(0, count));
                        ciphertextLength -= count;
                    }
                }

                File.Move(temporary, destination, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keys);
        }
    }

    private static string TemporaryPath(string destination)
        => Path.Combine(Path.GetDirectoryName(destination)!, $".autosysadmin-{Guid.NewGuid():N}.tmp");

    private static byte[] DeriveKeys(string password, ReadOnlySpan<byte> salt)
    {
        var masterKey = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, KeySize);
        try
        {
            var keys = new byte[2 * KeySize];
            HKDF.Expand(HashAlgorithmName.SHA256, masterKey, keys, "AutoSysAdmin ASA2 file keys"u8);
            return keys;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(masterKey);
        }
    }

    private static Aes CreateCipher(ReadOnlySpan<byte> key, ReadOnlySpan<byte> iv)
    {
        var cipher = Aes.Create();
        cipher.Mode = CipherMode.CBC;
        cipher.Padding = PaddingMode.PKCS7;
        cipher.SetKey(key);
        cipher.IV = iv.ToArray();
        return cipher;
    }

    private static async Task<byte[]> ReadTagAsync(Stream input, long length, byte[] keys)
    {
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, keys.AsSpan(KeySize, KeySize));
        var buffer = new byte[BufferSize];
        while (length > 0)
        {
            var count = (int)Math.Min(buffer.Length, length);
            await input.ReadExactlyAsync(buffer.AsMemory(0, count));
            hmac.AppendData(buffer, 0, count);
            length -= count;
        }

        return hmac.GetHashAndReset();
    }
}
