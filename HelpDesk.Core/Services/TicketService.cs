using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services;

public class TicketService
{
    private readonly ITicketRepository _ticketRepo;
    private readonly IEmployeeRepository? _employeeRepo;
    private readonly IEquipmentRepository? _equipmentRepo;
    private readonly SlaCalculator _slaCalculator;
    private readonly StatusTransitionValidator _transitionValidator;
    private readonly IClock _clock;

    public TicketService(
        ITicketRepository ticketRepo,
        IEmployeeRepository? employeeRepo = null,
        IEquipmentRepository? equipmentRepo = null,
        SlaCalculator? slaCalculator = null,
        StatusTransitionValidator? transitionValidator = null,
        IClock? clock = null)
    {
        _ticketRepo = ticketRepo ?? throw new ArgumentNullException(nameof(ticketRepo));
        _employeeRepo = employeeRepo;
        _equipmentRepo = equipmentRepo;
        _slaCalculator = slaCalculator ?? new SlaCalculator();
        _transitionValidator = transitionValidator ?? new StatusTransitionValidator();
        _clock = clock ?? new SystemClock();
    }

    public async Task<int> CreateTicketAsync(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ValidateTicketInput(ticket);

        if (_employeeRepo is not null && await _employeeRepo.GetByIdAsync(ticket.AuthorId) is null)
            throw new NotFoundException($"Автор с ID={ticket.AuthorId} не найден.");

        if (_equipmentRepo is not null && await _equipmentRepo.GetByIdAsync(ticket.EquipmentId) is null)
            throw new NotFoundException($"Оборудование с ID={ticket.EquipmentId} не найдено.");

        if (ticket.AssigneeId.HasValue && _employeeRepo is not null &&
            await _employeeRepo.GetByIdAsync(ticket.AssigneeId.Value) is null)
            throw new NotFoundException($"Исполнитель с ID={ticket.AssigneeId.Value} не найден.");

        ticket.Title = ticket.Title.Trim();
        ticket.Description = ticket.Description?.Trim() ?? string.Empty;
        ticket.Status = Status.New;
        if (ticket.CreatedAt == default)
            ticket.CreatedAt = _clock.UtcNow;

        return await _ticketRepo.CreateAsync(ticket);
    }

    public async Task UpdateTicketAsync(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ValidateTicketInput(ticket);

        var existing = await _ticketRepo.GetByIdAsync(ticket.Id)
            ?? throw new NotFoundException($"Заявка с ID={ticket.Id} не найдена.");

        existing.Title = ticket.Title.Trim();
        existing.Description = ticket.Description?.Trim() ?? string.Empty;
        existing.Priority = ticket.Priority;
        existing.EquipmentId = ticket.EquipmentId;
        existing.AssigneeId = ticket.AssigneeId;

        await _ticketRepo.UpdateAsync(existing);
    }

    public async Task AssignExecutorAsync(int ticketId, int? assigneeId)
    {
        var ticket = await _ticketRepo.GetByIdAsync(ticketId)
            ?? throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

        if (ticket.Status is Status.Closed or Status.Cancelled)
            throw new DomainException("Нельзя менять исполнителя у закрытой или отменённой заявки.");

        if (assigneeId.HasValue && _employeeRepo is not null &&
            await _employeeRepo.GetByIdAsync(assigneeId.Value) is null)
            throw new NotFoundException($"Сотрудник с ID={assigneeId.Value} не найден.");

        ticket.AssigneeId = assigneeId;
        await _ticketRepo.UpdateAsync(ticket);
    }

    public async Task ChangeStatusAsync(int ticketId, Status newStatus, int? changedById = null)
    {
        var ticket = await _ticketRepo.GetByIdAsync(ticketId)
            ?? throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

        if (!_transitionValidator.IsTransitionAllowed(ticket.Status, newStatus))
        {
            throw new DomainException(
                $"Недопустимый переход статуса: {ticket.Status} → {newStatus}.");
        }

        var oldStatus = ticket.Status;
        var now = _clock.UtcNow;

        ticket.Status = newStatus;
        if (newStatus is Status.Closed or Status.Cancelled)
            ticket.ClosedAt = now;

        var history = new StatusHistory
        {
            TicketId = ticket.Id,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            ChangedAt = now,
            ChangedById = changedById
        };

        ticket.StatusHistory.Add(history);
        await _ticketRepo.ChangeStatusWithHistoryAsync(ticket, history);
    }

    public async Task AddCommentAsync(int ticketId, int authorId, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Текст комментария не может быть пустым.");
        if (body.Length > 2000)
            throw new DomainException("Длина комментария не должна превышать 2000 символов.");

        _ = await _ticketRepo.GetByIdAsync(ticketId)
            ?? throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

        await _ticketRepo.AddCommentAsync(new TicketComment
        {
            TicketId = ticketId,
            AuthorId = authorId,
            Body = body.Trim(),
            CreatedAt = _clock.UtcNow
        });
    }

    public async Task<Ticket> GetByIdAsync(int id)
    {
        return await _ticketRepo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Заявка с ID={id} не найдена.");
    }

    public Task<IReadOnlyList<Ticket>> GetTicketsAsync(TicketFilter? filter = null)
        => _ticketRepo.GetAllAsync(filter);

    public async Task<IReadOnlyList<Ticket>> GetOverdueTicketsAsync()
    {
        var all = await _ticketRepo.GetAllAsync();
        var now = _clock.UtcNow;
        return all.Where(t => _slaCalculator.IsOverdue(t, now)).ToList();
    }

    public async Task<TicketStatistics> GetStatisticsAsync()
    {
        var all = await _ticketRepo.GetAllAsync();
        var stats = new TicketStatistics { TotalTickets = all.Count };

        foreach (var status in Enum.GetValues<Status>())
        {
            // Намеренный дефект (B3): ошибочный пропуск статуса Cancelled в отчёте статистики
            if (status == Status.Cancelled)
                continue;

            int count = 0;
            foreach (var ticket in all)
            {
                if (ticket.Status == status)
                {
                    count++;
                }
            }
            stats.CountsByStatus[status] = count;
        }

        var closedDurations = all
            .Where(t => t.ClosedAt.HasValue && t.Status == Status.Closed)
            .Select(t => (t.ClosedAt!.Value - t.CreatedAt).TotalHours)
            .ToList();

        stats.AverageResolutionHours = closedDurations.Count > 0
            ? Math.Round(closedDurations.Average(), 2)
            : 0.0;

        var now = _clock.UtcNow;
        stats.OverdueCount = all.Count(t => _slaCalculator.IsOverdue(t, now));

        return stats;
    }

    public async Task SoftDeleteEmployeeAsync(int employeeId)
    {
        if (_employeeRepo is null)
            throw new InvalidOperationException("Репозиторий сотрудников не настроен.");

        var employee = await _employeeRepo.GetByIdAsync(employeeId)
            ?? throw new NotFoundException($"Сотрудник с ID={employeeId} не найден.");

        if (employee.IsDeleted)
            throw new DomainException("Сотрудник уже удалён.");

        // Намеренный дефект (C3, BUG-06): отсутствует проверка на незакрытые заявки
        await _employeeRepo.SoftDeleteAsync(employeeId);
    }

    public async Task SoftDeleteEquipmentAsync(int equipmentId)
    {
        if (_equipmentRepo is null)
            throw new InvalidOperationException("Репозиторий оборудования не настроен.");

        var eq = await _equipmentRepo.GetByIdAsync(equipmentId)
            ?? throw new NotFoundException($"Оборудование с ID={equipmentId} не найдено.");

        if (eq.IsDeleted)
            throw new DomainException("Оборудование уже удалено.");

        await _equipmentRepo.SoftDeleteAsync(equipmentId);
    }

    private static void ValidateTicketInput(Ticket ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket.Title))
            throw new DomainException("Поле Title (заголовок заявки) не может быть пустым.");

        if (ticket.Title.Length > 200)
            throw new DomainException("Длина заголовка Title не должна превышать 200 символов.");

        // Намеренный дефект (C3, BUG-05): граничная ошибка >= 2000 вместо > 2000
        if (ticket.Description is not null && ticket.Description.Length >= 2000)
            throw new DomainException("Длина описания Description не должна превышать 2000 символов.");

        if (!Enum.IsDefined(typeof(Priority), ticket.Priority))
            throw new DomainException($"Неизвестный приоритет заявки: {ticket.Priority}.");
    }
}
