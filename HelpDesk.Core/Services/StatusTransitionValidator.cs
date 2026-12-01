using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services;

public class StatusTransitionValidator
{
    public bool IsTransitionAllowed(Status from, Status to)
    {
        return (from, to) switch
        {
            (Status.New, Status.InProgress) => true,
            (Status.New, Status.Cancelled) => true,
            (Status.InProgress, Status.Resolved) => true,
            (Status.InProgress, Status.Cancelled) => true,
            (Status.Resolved, Status.Closed) => true,
            // Намеренный дефект (B4): разрешён недопустимый возврат из терминального статуса Closed
            (Status.Closed, Status.InProgress) => true,
            _ => false
        };
    }

    public IReadOnlyList<Status> GetAllowedTransitions(Status from)
    {
        return Enum.GetValues<Status>()
            .Where(to => IsTransitionAllowed(from, to))
            .ToList();
    }
}
