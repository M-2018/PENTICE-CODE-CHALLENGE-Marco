using System.Text.Json;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Infrastructure;

public class FileBookingStore : IBookingStore
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public FileBookingStore(IWebHostEnvironment env)
    {
        _filePath = Path.Combine(env.ContentRootPath, "bookings.json");
        if (!File.Exists(_filePath))
            File.WriteAllText(_filePath, "[]");
    }

    private async Task<List<Booking>> ReadAllUnsafeAsync()
    {
        if (!File.Exists(_filePath)) return new List<Booking>();
        var json = await File.ReadAllTextAsync(_filePath);
        return string.IsNullOrWhiteSpace(json)
            ? new List<Booking>()
            : JsonSerializer.Deserialize<List<Booking>>(json) ?? new();
    }

    private async Task WriteAllUnsafeAsync(List<Booking> bookings)
    {
        var tmp = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(bookings, JsonOptions);
        await File.WriteAllTextAsync(tmp, json);
        File.Move(tmp, _filePath, overwrite: true);
    }

    public async Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try { return (await ReadAllUnsafeAsync()).AsReadOnly(); }
        finally { _lock.Release(); }
    }

    public async Task<Booking?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try { return (await ReadAllUnsafeAsync()).FirstOrDefault(b => b.Code == code); }
        finally { _lock.Release(); }
    }

    public async Task<Booking?> GetByReservationIdAsync(string reservationId, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try { return (await ReadAllUnsafeAsync()).FirstOrDefault(b => b.ReservationId == reservationId); }
        finally { _lock.Release(); }
    }

    public async Task<bool> ExistsCodeAsync(string code, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try { return (await ReadAllUnsafeAsync()).Any(b => b.Code == code); }
        finally { _lock.Release(); }
    }

    public async Task SaveAsync(Booking booking, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var list = await ReadAllUnsafeAsync();
            list.Add(booking);
            await WriteAllUnsafeAsync(list);
        }
        finally { _lock.Release(); }
    }

    public async Task UpdateAsync(Booking booking, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var list = await ReadAllUnsafeAsync();
            var idx = list.FindIndex(b => b.Code == booking.Code);
            if (idx >= 0) list[idx] = booking;
            await WriteAllUnsafeAsync(list);
        }
        finally { _lock.Release(); }
    }

    public async Task<string> GenerateUniqueCodeAsync(Func<string> generator, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var list = await ReadAllUnsafeAsync();
            for (int i = 0; i < 50; i++)
            {
                var code = generator();
                if (list.All(b => b.Code != code))
                    return code;
            }
            throw new InvalidOperationException("Could not generate unique code after 50 attempts.");
        }
        finally { _lock.Release(); }
    }
}