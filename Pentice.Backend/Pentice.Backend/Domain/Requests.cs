namespace Pentice.Backend.Domain;

public record BookingRequest(string ReservationId, string Guest);
public record GuestModeRequest(string Mode);
public record DeliveryPayload(string DeliveryId, string ConfirmationCode, string ReservationId);