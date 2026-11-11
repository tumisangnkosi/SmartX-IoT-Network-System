using System.Security.Cryptography;

namespace SmartX.Api.Services;

/// <summary>
/// Encrypts/decrypts uploaded files using AES-256-CBC. Each file gets
/// a fresh random IV, prepended to the encrypted output — the IV is
/// not secret, but must be unique per encryption under the same key.
/// </summary>
public class FileEncryptionService
{
    private readonly byte[] _key;

    public FileEncryptionService(IConfiguration config)
    {
        var hexKey = config["FileEncryption:Key"]
            ?? throw new InvalidOperationException("FileEncryption:Key is not configured.");

        _key = Convert.FromHexString(hexKey);

        if (_key.Length != 32)
            throw new InvalidOperationException("FileEncryption:Key must be 32 bytes (64 hex characters) for AES-256.");
    }

    /// <summary>
    /// Encrypts the input stream and writes [IV][ciphertext] to the destination path.
    /// </summary>
    public async Task EncryptToFileAsync(Stream inputStream, string destinationPath)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV(); // fresh random IV per file

        await using var outputFile = File.Create(destinationPath);

        // Store the IV in plain (unencrypted) bytes at the start of the file —
        // it's required to decrypt but is not itself secret.
        await outputFile.WriteAsync(aes.IV);

        await using var cryptoStream = new CryptoStream(outputFile, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await inputStream.CopyToAsync(cryptoStream);
    }

    /// <summary>
    /// Reads an encrypted file (IV + ciphertext) and returns the decrypted bytes.
    /// </summary>
    public async Task<byte[]> DecryptFromFileAsync(string sourcePath)
    {
        await using var inputFile = File.OpenRead(sourcePath);

        using var aes = Aes.Create();
        aes.Key = _key;

        var iv = new byte[aes.IV.Length];
        await inputFile.ReadExactlyAsync(iv);
        aes.IV = iv;

        await using var cryptoStream = new CryptoStream(inputFile, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using var resultStream = new MemoryStream();
        await cryptoStream.CopyToAsync(resultStream);
        return resultStream.ToArray();
    }
}