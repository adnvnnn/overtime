namespace Overtime.Data.Entities.Payments;

public enum PaymentStatus
{
    AwaitingConfirmation,
    AwaitingGateway,
    Paid,
    Failed,
}
