using HelpDesk.Core.Models;

namespace HelpDesk.Core.Interfaces;

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(int id);
    Task<IReadOnlyList<Ticket>> GetAllAsync(TicketFilter? filter = null);
    Task<int> CreateAsync(Ticket ticket);
    Task UpdateAsync(Ticket ticket);
    Task ChangeStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry);
    Task AddCommentAsync(TicketComment comment);
    Task<bool> HasOpenTicketsForAssigneeAsync(int employeeId);
}

public interface IEmployeeRepository
{
    Task<IReadOnlyList<Employee>> GetAllActiveAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task<int> CreateAsync(Employee employee);
    Task SoftDeleteAsync(int id);
}

public interface IEquipmentRepository
{
    Task<IReadOnlyList<Equipment>> GetAllActiveAsync();
    Task<Equipment?> GetByIdAsync(int id);
    Task<int> CreateAsync(Equipment equipment);
    Task SoftDeleteAsync(int id);
}
