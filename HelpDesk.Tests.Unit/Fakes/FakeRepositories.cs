using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Tests.Unit.Fakes;

public class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; }

    public FixedClock(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }
}

public class FakeTicketRepository : ITicketRepository
{
    public List<Ticket> Storage { get; } = new();
    public List<StatusHistory> HistoryLog { get; } = new();
    public List<TicketComment> CommentsLog { get; } = new();

    public Task<Ticket?> GetByIdAsync(int id) =>
        Task.FromResult(Storage.FirstOrDefault(t => t.Id == id));

    public Task<IReadOnlyList<Ticket>> GetAllAsync(TicketFilter? filter = null)
    {
        IEnumerable<Ticket> q = Storage;
        if (filter is not null)
        {
            if (filter.Status.HasValue) q = q.Where(t => t.Status == filter.Status.Value);
            if (filter.Priority.HasValue) q = q.Where(t => t.Priority == filter.Priority.Value);
            if (filter.AssigneeId.HasValue) q = q.Where(t => t.AssigneeId == filter.AssigneeId.Value);
            if (filter.CreatedFrom.HasValue) q = q.Where(t => t.CreatedAt >= filter.CreatedFrom.Value);
            if (filter.CreatedTo.HasValue) q = q.Where(t => t.CreatedAt <= filter.CreatedTo.Value);
        }
        return Task.FromResult<IReadOnlyList<Ticket>>(q.ToList());
    }

    public Task<int> CreateAsync(Ticket ticket)
    {
        ticket.Id = Storage.Count == 0 ? 1 : Storage.Max(t => t.Id) + 1;
        Storage.Add(ticket);
        return Task.FromResult(ticket.Id);
    }

    public Task UpdateAsync(Ticket ticket) => Task.CompletedTask;

    public Task ChangeStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry)
    {
        HistoryLog.Add(historyEntry);
        return Task.CompletedTask;
    }

    public Task AddCommentAsync(TicketComment comment)
    {
        CommentsLog.Add(comment);
        return Task.CompletedTask;
    }

    public Task<bool> HasOpenTicketsForAssigneeAsync(int employeeId)
    {
        var hasOpen = Storage.Any(t =>
            t.AssigneeId == employeeId &&
            t.Status is not (Status.Closed or Status.Cancelled));
        return Task.FromResult(hasOpen);
    }
}

public class FakeEmployeeRepository : IEmployeeRepository
{
    public List<Employee> Storage { get; } = new();

    public Task<IReadOnlyList<Employee>> GetAllActiveAsync() =>
        Task.FromResult<IReadOnlyList<Employee>>(Storage.Where(e => !e.IsDeleted).ToList());

    public Task<Employee?> GetByIdAsync(int id) =>
        Task.FromResult(Storage.FirstOrDefault(e => e.Id == id));

    public Task<int> CreateAsync(Employee employee)
    {
        employee.Id = Storage.Count == 0 ? 1 : Storage.Max(e => e.Id) + 1;
        Storage.Add(employee);
        return Task.FromResult(employee.Id);
    }

    public Task SoftDeleteAsync(int id)
    {
        var emp = Storage.FirstOrDefault(e => e.Id == id);
        if (emp is not null) emp.IsDeleted = true;
        return Task.CompletedTask;
    }
}

public class FakeEquipmentRepository : IEquipmentRepository
{
    public List<Equipment> Storage { get; } = new();

    public Task<IReadOnlyList<Equipment>> GetAllActiveAsync() =>
        Task.FromResult<IReadOnlyList<Equipment>>(Storage.Where(e => !e.IsDeleted).ToList());

    public Task<Equipment?> GetByIdAsync(int id) =>
        Task.FromResult(Storage.FirstOrDefault(e => e.Id == id));

    public Task<int> CreateAsync(Equipment equipment)
    {
        equipment.Id = Storage.Count == 0 ? 1 : Storage.Max(e => e.Id) + 1;
        Storage.Add(equipment);
        return Task.FromResult(equipment.Id);
    }

    public Task SoftDeleteAsync(int id)
    {
        var eq = Storage.FirstOrDefault(e => e.Id == id);
        if (eq is not null) eq.IsDeleted = true;
        return Task.CompletedTask;
    }
}
