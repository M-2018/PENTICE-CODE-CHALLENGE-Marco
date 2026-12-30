namespace Pentice.Backend.Domain;

public enum DeliveryStatus { Pending, Delivered }

public class Booking
{
    public string ReservationId { get; set; } = string.Empty;
    public string Guest { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string DeliveryId { get; set; } = Guid.NewGuid().ToString();
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
}