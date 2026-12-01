namespace HelpDesk.Core.Models;

public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public class Equipment
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public class StatusHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Status? FromStatus { get; set; }
    public Status ToStatus { get; set; }
    public Status NewStatus => ToStatus;
    public DateTimeOffset ChangedAt { get; set; }
    public int? ChangedById { get; set; }
    public string? ChangedByName { get; set; }
}

public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int AuthorId { get; set; }
    public string? AuthorName { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class Ticket
{
    public int Id { get; set; }
    public int AuthorId { get; set; }
    public int EquipmentId { get; set; }
    public int? AssigneeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Priority Priority { get; set; } = Priority.Normal;
    public Status Status { get; set; } = Status.New;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    // Поля для отображения (заполняются при JOIN в репозитории)
    public string? AuthorName { get; set; }
    public string? EquipmentName { get; set; }
    public string? EquipmentInventoryNumber { get; set; }
    public string? AssigneeName { get; set; }

    public List<StatusHistory> StatusHistory { get; set; } = new();
    public List<TicketComment> Comments { get; set; } = new();
}

public class TicketFilter
{
    public Status? Status { get; set; }
    public Priority? Priority { get; set; }
    public int? AssigneeId { get; set; }
    public DateTimeOffset? CreatedFrom { get; set; }
    public DateTimeOffset? CreatedTo { get; set; }
}

public class TicketStatistics
{
    public Dictionary<Status, int> CountsByStatus { get; set; } = new();
    public double AverageResolutionHours { get; set; }
    public int OverdueCount { get; set; }
    public int TotalTickets { get; set; }
}
