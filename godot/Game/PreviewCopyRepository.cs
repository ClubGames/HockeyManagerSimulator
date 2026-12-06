using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Isolated storage for explicitly copied legacy exports, not playable save slots.
/// Each file contains metadata and the complete original UTF-8 text, with integrity check.
/// </summary>
public sealed class PreviewCopyRepository
{
    public const int MaxBytes = 32 * 1024 * 1024;
    private const int MaxHeader = 4096, MaxSlots = 64;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("HMSPREVIEW1\n");
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly string _directory;
    private sealed record Header(string Name, long Created, string Digest);
    public sealed record Entry(string Id, string Name, long Created, bool Damaged);
    public PreviewCopyRepository(string directory) { _directory = Path.GetFullPath(directory); }

    private string PathFor(string id)
    {
        if (!Guid.TryParseExact(id, "N", out var parsed) || parsed.ToString("N") != id) throw new ArgumentException("Invalid copy id");
        return Path.Combine(_directory, id + ".hmsc");
    }
    private static string ValidName(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0 || name.Length > 48 || name.Any(char.IsControl)) throw new ArgumentException("Название должно содержать от 1 до 48 символов без управляющих знаков.");
        return name;
    }
    public Entry Add(string text, string name)
    {
        name = ValidName(name);
        if (text == null || Utf8.GetByteCount(text) > MaxBytes) throw new ArgumentException("Файл слишком велик (максимум 32 МБ).");
        if (!LegacySaveEnvelope.TryRead(text, out _)) throw new ArgumentException("Файл не распознан как карьера.");
        Directory.CreateDirectory(_directory);
        if (Directory.EnumerateFiles(_directory, "*.hmsc").Take(MaxSlots).Count() >= MaxSlots) throw new IOException("Достигнут предел в 64 копии.");
        string id = Guid.NewGuid().ToString("N");
        byte[] payload = Utf8.GetBytes(text);
        var header = new Header(name, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Convert.ToHexString(SHA256.HashData(payload)));
        Write(id, header, payload, false);
        return new Entry(id, header.Name, header.Created, false);
    }
    public IReadOnlyList<Entry> List()
    {
        if (!Directory.Exists(_directory)) return Array.Empty<Entry>();
        var result = new List<Entry>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.hmsc"))
        {
            string id = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!Guid.TryParseExact(id, "N", out var guid) || guid.ToString("N") != id) continue;
            try { var (header, _) = ReadFile(id); result.Add(new Entry(id, header.Name, header.Created, false)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or JsonException or DecoderFallbackException or ArgumentException)
            { result.Add(new Entry(id, "Повреждённая копия", 0, true)); }
        }
        return result.OrderByDescending(e => e.Created).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray();
    }
    public string Read(string id)
    {
        var (_, payload) = ReadFile(id); return Utf8.GetString(payload);
    }
    public void Rename(string id, string name)
    {
        name = ValidName(name); var (header, payload) = ReadFile(id);
        Write(id, header with { Name = name }, payload, true);
    }
    public void Delete(string id) => File.Delete(PathFor(id));

    private (Header, byte[]) ReadFile(string id)
    {
        using var stream = new FileStream(PathFor(id), FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length < Magic.Length + 4 || stream.Length > Magic.Length + 4L + MaxHeader + MaxBytes) throw new FormatException("Некорректный размер копии.");
        var magic = new byte[Magic.Length]; stream.ReadExactly(magic);
        if (!magic.SequenceEqual(Magic)) throw new FormatException("Неизвестный формат копии.");
        var len = new byte[4]; stream.ReadExactly(len);
        int headerLength = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(len);
        if (headerLength <= 0 || headerLength > MaxHeader || headerLength > stream.Length - stream.Position) throw new FormatException("Повреждён заголовок копии.");
        var headerBytes = new byte[headerLength]; stream.ReadExactly(headerBytes);
        var header = JsonSerializer.Deserialize<Header>(headerBytes) ?? throw new FormatException("Нет заголовка копии.");
        ValidName(header.Name);
        if (header.Digest == null || header.Digest.Length != 64) throw new FormatException("Нет контрольной суммы.");
        var length = stream.Length - stream.Position;
        if (length > MaxBytes) throw new FormatException("Копия слишком велика.");
        byte[] payload = new byte[(int)length]; stream.ReadExactly(payload);
        if (!StringComparer.Ordinal.Equals(header.Digest, Convert.ToHexString(SHA256.HashData(payload)))) throw new FormatException("Контрольная сумма копии не совпадает.");
        return (header, payload);
    }
    private void Write(string id, Header header, byte[] payload, bool replace)
    {
        string destination = PathFor(id), tmp = Path.Combine(_directory, "." + Guid.NewGuid().ToString("N") + ".tmp");
        byte[] meta = JsonSerializer.SerializeToUtf8Bytes(header);
        if (meta.Length > MaxHeader) throw new ArgumentException("Название слишком велико.");
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(Magic); Span<byte> len = stackalloc byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(len, meta.Length);
                stream.Write(len); stream.Write(meta); stream.Write(payload); stream.Flush(true);
            }
            File.Move(tmp, destination, replace);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}
