using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services;

public class SlaCalculator
{
    public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
    {
        return priority switch
        {
            Priority.Critical => createdAt.AddHours(4),
            Priority.High => createdAt.AddHours(8),
            Priority.Normal => createdAt.AddHours(24),
            Priority.Low => createdAt.AddHours(72),
            _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Неизвестный приоритет заявки.")
        };
    }

    public DateTimeOffset CalculateSlaDeadline(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        return CalculateSlaDeadline(ticket.CreatedAt, ticket.Priority);
    }

    public bool IsOverdue(Ticket ticket, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        if (ticket.Status is Status.Closed or Status.Cancelled or Status.Resolved)
            return false;

        var deadline = CalculateSlaDeadline(ticket);
        return nowUtc > deadline;
    }
}
