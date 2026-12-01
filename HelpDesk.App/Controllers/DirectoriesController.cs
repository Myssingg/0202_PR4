using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.App.Controllers;

public class DirectoriesController : Controller
{
    private readonly IEmployeeRepository _employeeRepo;
    private readonly IEquipmentRepository _equipmentRepo;
    private readonly TicketService _ticketService;

    public DirectoriesController(
        IEmployeeRepository employeeRepo,
        IEquipmentRepository equipmentRepo,
        TicketService ticketService)
    {
        _employeeRepo = employeeRepo;
        _equipmentRepo = equipmentRepo;
        _ticketService = ticketService;
    }

    public async Task<IActionResult> Employees()
    {
        var list = await _employeeRepo.GetAllActiveAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(string fullName, string position, string department)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(position) || string.IsNullOrWhiteSpace(department))
        {
            TempData["Error"] = "Все поля сотрудника должны быть заполнены.";
            return RedirectToAction(nameof(Employees));
        }

        await _employeeRepo.CreateAsync(new Employee
        {
            FullName = fullName.Trim(),
            Position = position.Trim(),
            Department = department.Trim()
        });
        TempData["Success"] = "Сотрудник добавлен.";
        return RedirectToAction(nameof(Employees));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoftDeleteEmployee(int id)
    {
        try
        {
            await _ticketService.SoftDeleteEmployeeAsync(id);
            TempData["Success"] = "Сотрудник помечен как удалённый (is_deleted = true).";
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Employees));
    }

    public async Task<IActionResult> Equipment()
    {
        var list = await _equipmentRepo.GetAllActiveAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEquipment(string inventoryNumber, string name, string department)
    {
        if (string.IsNullOrWhiteSpace(inventoryNumber) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(department))
        {
            TempData["Error"] = "Все поля оборудования должны быть заполнены.";
            return RedirectToAction(nameof(Equipment));
        }

        try
        {
            await _equipmentRepo.CreateAsync(new Equipment
            {
                InventoryNumber = inventoryNumber.Trim(),
                Name = name.Trim(),
                Department = department.Trim()
            });
            TempData["Success"] = "Оборудование добавлено.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Не удалось добавить оборудование: {ex.Message}";
        }
        return RedirectToAction(nameof(Equipment));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoftDeleteEquipment(int id)
    {
        try
        {
            await _ticketService.SoftDeleteEquipmentAsync(id);
            TempData["Success"] = "Оборудование помечено как удалённое (is_deleted = true).";
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Equipment));
    }
}
