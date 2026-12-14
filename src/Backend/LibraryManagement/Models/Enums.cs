using System.Text.Json.Serialization;

namespace LibraryManagement.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RoleName
{
    ADMINISTRATOR,
    LIBRARIAN,
    READER,
    LIBRARY_MANAGER
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CopyStatus
{
    AVAILABLE,
    ON_LOAN,
    ON_HOLD,
    DAMAGED,
    LOST,
    WITHDRAWN
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReaderStatus
{
    ACTIVE,
    SUSPENDED,
    EXPIRED,
    CLOSED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MembershipStatus
{
    ACTIVE,
    EXPIRED,
    CANCELLED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LoanStatus
{
    ACTIVE,
    RETURNED,
    LOST
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RenewBlockReason
{
    OVERDUE,
    MAX_RENEWALS_REACHED,
    RESERVED_BY_OTHER
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReturnCondition
{
    GOOD,
    DAMAGED,
    LOST
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReservationStatus
{
    PENDING,
    READY,
    FULFILLED,
    CANCELLED,
    EXPIRED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PenaltyType
{
    OVERDUE,
    LOST,
    DAMAGED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PenaltyStatus
{
    UNPAID,
    PARTIALLY_PAID,
    PAID,
    WAIVED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethod
{
    CASH,
    CARD,
    TRANSFER,
    ONLINE
}
