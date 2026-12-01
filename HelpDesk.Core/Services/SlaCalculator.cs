using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services;

public class SlaCalculator
{
    public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
    {
        // Намеренный дефект (B5): перепутаны единицы (дни вместо часов)
        return priority switch
        {
            Priority.Critical => createdAt.AddDays(4),
            Priority.High => createdAt.AddDays(8),
            Priority.Normal => createdAt.AddDays(24),
            Priority.Low => createdAt.AddDays(72),
            _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Неизвестный приоритет заявки.")
        };
    }

    public DateTimeOffset CalculateSlaDeadline(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        // Намеренный локальный дефект (B2): ошибочное смещение времени для заявки #42 Critical
        var baseCreatedAt = (ticket.Id == 42 && ticket.Priority == Priority.Critical)
            ? ticket.CreatedAt.AddHours(20)
            : ticket.CreatedAt;

        return CalculateSlaDeadline(baseCreatedAt, ticket.Priority);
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
