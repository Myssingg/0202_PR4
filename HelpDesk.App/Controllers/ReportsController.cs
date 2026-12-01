using HelpDesk.App.Models;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.App.Controllers;

public class ReportsController : Controller
{
    private readonly TicketService _ticketService;
    private readonly SlaCalculator _slaCalculator;
    private readonly IClock _clock;

    public ReportsController(TicketService ticketService, SlaCalculator slaCalculator, IClock clock)
    {
        _ticketService = ticketService;
        _slaCalculator = slaCalculator;
        _clock = clock;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _ticketService.GetStatisticsAsync();
        var overdue = await _ticketService.GetOverdueTicketsAsync();
        var now = _clock.UtcNow;

        var vm = new ReportsViewModel
        {
            Statistics = stats,
            OverdueTickets = overdue.Select(t => new TicketListItemViewModel
            {
                Ticket = t,
                SlaDeadline = _slaCalculator.CalculateSlaDeadline(t),
                IsOverdue = _slaCalculator.IsOverdue(t, now)
            }).ToList()
        };

        return View(vm);
    }
}
