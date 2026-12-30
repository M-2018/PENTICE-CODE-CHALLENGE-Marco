using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Moq;
using Pentice.Backend.Domain;
using Pentice.Backend.Infrastructure;

namespace Pentice.Backend.Tests.Unit;

public class FileBookingStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FileBookingStore _store;

    public FileBookingStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pentice-tests-" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.ContentRootPath).Returns(_tempDir);
        _store = new FileBookingStore(env.Object);
    }

    [Fact]
    public async Task SaveAndGetByCode_ShouldRoundTrip()
    {
        var b = new Booking { ReservationId = "R1", Guest = "a@b.com", Code = "abc12" };
        await _store.SaveAsync(b);

        var found = await _store.GetByCodeAsync("abc12");
        found.Should().NotBeNull();
        found!.ReservationId.Should().Be("R1");
    }

    [Fact]
    public async Task GenerateUniqueCode_ShouldRetryOnCollision()
    {
        await _store.SaveAsync(new Booking { ReservationId = "R1", Guest = "a@b.com", Code = "aaaaa" });

        var queue = new Queue<string>(new[] { "aaaaa", "bbbbb" });
        var code = await _store.GenerateUniqueCodeAsync(() => queue.Dequeue());

        code.Should().Be("bbbbb");
    }

    [Fact]
    public async Task ConcurrentSaves_ShouldNotLoseData()
    {
        var tasks = Enumerable.Range(0, 20).Select(i =>
            _store.SaveAsync(new Booking { ReservationId = $"R{i}", Guest = "x", Code = $"c{i:D4}x" }));
        await Task.WhenAll(tasks);

        var all = await _store.GetAllAsync();
        all.Should().HaveCount(20);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, true); } catch { }
    }
}