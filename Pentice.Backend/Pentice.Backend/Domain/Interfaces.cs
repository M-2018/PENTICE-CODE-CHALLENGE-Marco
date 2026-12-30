namespace Pentice.Backend.Domain;

public interface IBookingStore
{
    Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken ct = default);
    Task<Booking?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<Booking?> GetByReservationIdAsync(string reservationId, CancellationToken ct = default);
    Task<bool> ExistsCodeAsync(string code, CancellationToken ct = default);
    Task SaveAsync(Booking booking, CancellationToken ct = default);
    Task UpdateAsync(Booking booking, CancellationToken ct = default);
    Task<string> GenerateUniqueCodeAsync(Func<string> generator, CancellationToken ct = default);
}

public interface ICodeGenerator
{
    string Generate();
}

public interface IRetryPolicy
{
    TimeSpan GetDelay(int attempt);
}

public interface IDeliveryChannel
{
    Task<bool> DeliverAsync(Booking booking, CancellationToken ct = default);
}