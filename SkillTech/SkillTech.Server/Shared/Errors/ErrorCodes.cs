namespace SkillTech.Server.Shared.Errors;

/// <summary>
/// Baseline stable application error codes referenced across the API specification.
/// </summary>
public static class ErrorCodes
{
    public const string SlotUnavailable = "SLOT_UNAVAILABLE";
    public const string TrainerNotApproved = "TRAINER_NOT_APPROVED";
    public const string RoomCapacityExceeded = "ROOM_CAPACITY_EXCEEDED";
    public const string BookingHoldExpired = "BOOKING_HOLD_EXPIRED";
    public const string PaymentVerificationFailed = "PAYMENT_VERIFICATION_FAILED";
    public const string RefundNotAllowed = "REFUND_NOT_ALLOWED";
}
