namespace TeamCore.Models;

public enum UserRole
{
    Admin,
    Director,
    Treasurer,
    Coach,
    Member
}

public enum MemberType
{
    Parent,
    AdultAthlete
}

public enum EnrollmentStatus
{
    Pending,
    Active,
    Suspended,
    Withdrawn
}

public enum ChargeType
{
    Membership,
    Merchandise,
    Other
}

public enum ChargeStatus
{
    Pending,
    AwaitingValidation,
    Paid,
    Cancelled
}

public enum PaymentMethod
{
    Card,
    PayPal,
    PagoPA,
    BankTransfer,
    Cash
}

public enum OrderReason
{
    Enrollment,
    Replacement,
    Extra
}

public enum OrderStatus
{
    PendingPayment,
    Paid,
    Ready,
    Delivered,
    Cancelled
}

public enum EventType
{
    Match,
    Friendly,
    Training,
    Other
}

public enum RsvpStatus
{
    Pending,
    Confirmed,
    Declined
}

