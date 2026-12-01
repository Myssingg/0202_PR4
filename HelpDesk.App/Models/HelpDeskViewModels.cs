using HelpDesk.Core.Models;

namespace HelpDesk.App.Models;

public class TicketListViewModel
{
    public IReadOnlyList<TicketListItemViewModel> Tickets { get; set; } = Array.Empty<TicketListItemViewModel>();
    public IReadOnlyList<Employee> Employees { get; set; } = Array.Empty<Employee>();
    public TicketFilter Filter { get; set; } = new();
    public string? DefaultExecutorLabel { get; set; }
}

public class TicketListItemViewModel
{
    public Ticket Ticket { get; set; } = null!;
    public DateTimeOffset SlaDeadline { get; set; }
    public bool IsOverdue { get; set; }
}

public class TicketDetailsViewModel
{
    public Ticket Ticket { get; set; } = null!;
    public DateTimeOffset SlaDeadline { get; set; }
    public bool IsOverdue { get; set; }
    public IReadOnlyList<Status> AllowedTransitions { get; set; } = Array.Empty<Status>();
    public IReadOnlyList<Employee> Employees { get; set; } = Array.Empty<Employee>();
}

public class TicketFormViewModel
{
    public int Id { get; set; }
    public int AuthorId { get; set; }
    public int EquipmentId { get; set; }
    public int? AssigneeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Priority Priority { get; set; } = Priority.Normal;

    public IReadOnlyList<Employee> Employees { get; set; } = Array.Empty<Employee>();
    public IReadOnlyList<Equipment> EquipmentList { get; set; } = Array.Empty<Equipment>();
}

public class ReportsViewModel
{
    public TicketStatistics Statistics { get; set; } = new();
    public IReadOnlyList<TicketListItemViewModel> OverdueTickets { get; set; } = Array.Empty<TicketListItemViewModel>();
}
