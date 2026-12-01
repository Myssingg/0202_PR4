using HelpDesk.App.Models;
using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.App.Controllers;

public class TicketsController : Controller
{
    private readonly TicketService _ticketService;
    private readonly IEmployeeRepository _employeeRepo;
    private readonly IEquipmentRepository _equipmentRepo;
    private readonly SlaCalculator _slaCalculator;
    private readonly StatusTransitionValidator _transitionValidator;
    private readonly IClock _clock;

    public TicketsController(
        TicketService ticketService,
        IEmployeeRepository employeeRepo,
        IEquipmentRepository equipmentRepo,
        SlaCalculator slaCalculator,
        StatusTransitionValidator transitionValidator,
        IClock clock)
    {
        _ticketService = ticketService;
        _employeeRepo = employeeRepo;
        _equipmentRepo = equipmentRepo;
        _slaCalculator = slaCalculator;
        _transitionValidator = transitionValidator;
        _clock = clock;
    }

    public async Task<IActionResult> Index(
        Status? status,
        Priority? priority,
        int? assigneeId,
        DateTimeOffset? createdFrom,
        DateTimeOffset? createdTo)
    {
        var filter = new TicketFilter
        {
            Status = status,
            Priority = priority,
            AssigneeId = assigneeId,
            CreatedFrom = createdFrom,
            CreatedTo = createdTo
        };

        var tickets = await _ticketService.GetTicketsAsync(filter);
        var employees = await _employeeRepo.GetAllActiveAsync();
        var now = _clock.UtcNow;

        string defaultExecutorLabel = "Не назначен";
        try
        {
            // Намеренный дефект (B1): NullReferenceException при пустом списке исполнителей
            var firstExecutor = employees.FirstOrDefault();
            defaultExecutorLabel = firstExecutor!.FullName;
        }
        catch (Exception)
        {
            // Исключение перехватывается общим catch — точка падения скрыта без Exception Settings
            defaultExecutorLabel = "Ошибка загрузки исполнителей";
        }

        var vm = new TicketListViewModel
        {
            Filter = filter,
            Employees = employees,
            DefaultExecutorLabel = defaultExecutorLabel,
            Tickets = tickets.Select(t => new TicketListItemViewModel
            {
                Ticket = t,
                SlaDeadline = _slaCalculator.CalculateSlaDeadline(t),
                IsOverdue = _slaCalculator.IsOverdue(t, now)
            }).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var ticket = await _ticketService.GetByIdAsync(id);
            var employees = await _employeeRepo.GetAllActiveAsync();
            var now = _clock.UtcNow;

            var vm = new TicketDetailsViewModel
            {
                Ticket = ticket,
                SlaDeadline = _slaCalculator.CalculateSlaDeadline(ticket),
                IsOverdue = _slaCalculator.IsOverdue(ticket, now),
                AllowedTransitions = _transitionValidator.GetAllowedTransitions(ticket.Status),
                Employees = employees
            };
            return View(vm);
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new TicketFormViewModel
        {
            Employees = await _employeeRepo.GetAllActiveAsync(),
            EquipmentList = await _equipmentRepo.GetAllActiveAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketFormViewModel vm)
    {
        try
        {
            var id = await _ticketService.CreateTicketAsync(new Ticket
            {
                AuthorId = vm.AuthorId,
                EquipmentId = vm.EquipmentId,
                AssigneeId = vm.AssigneeId,
                Title = vm.Title ?? string.Empty,
                Description = vm.Description ?? string.Empty,
                Priority = vm.Priority
            });

            TempData["Success"] = $"Заявка #{id} успешно создана.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            vm.Employees = await _employeeRepo.GetAllActiveAsync();
            vm.EquipmentList = await _equipmentRepo.GetAllActiveAsync();
            return View(vm);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var ticket = await _ticketService.GetByIdAsync(id);
            var vm = new TicketFormViewModel
            {
                Id = ticket.Id,
                AuthorId = ticket.AuthorId,
                EquipmentId = ticket.EquipmentId,
                AssigneeId = ticket.AssigneeId,
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority,
                Employees = await _employeeRepo.GetAllActiveAsync(),
                EquipmentList = await _equipmentRepo.GetAllActiveAsync()
            };
            return View(vm);
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(TicketFormViewModel vm)
    {
        try
        {
            await _ticketService.UpdateTicketAsync(new Ticket
            {
                Id = vm.Id,
                EquipmentId = vm.EquipmentId,
                AssigneeId = vm.AssigneeId,
                Title = vm.Title ?? string.Empty,
                Description = vm.Description ?? string.Empty,
                Priority = vm.Priority
            });
            TempData["Success"] = $"Заявка #{vm.Id} обновлена.";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            vm.Employees = await _employeeRepo.GetAllActiveAsync();
            vm.EquipmentList = await _equipmentRepo.GetAllActiveAsync();
            return View(vm);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, Status newStatus, int? changedById)
    {
        try
        {
            await _ticketService.ChangeStatusAsync(id, newStatus, changedById);
            TempData["Success"] = $"Статус заявки #{id} изменён на {newStatus}.";
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignExecutor(int id, int? assigneeId)
    {
        try
        {
            await _ticketService.AssignExecutorAsync(id, assigneeId);
            TempData["Success"] = "Исполнитель обновлён.";
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, int authorId, string body)
    {
        try
        {
            await _ticketService.AddCommentAsync(id, authorId, body ?? string.Empty);
            TempData["Success"] = "Комментарий добавлен.";
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
