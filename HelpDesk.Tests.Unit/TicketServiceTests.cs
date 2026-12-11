using FluentAssertions;
using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using HelpDesk.Tests.Unit.Fakes;
using Xunit;

namespace HelpDesk.Tests.Unit;

public class TicketServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateTicket_ValidData_SavesTicketWithStatusNew()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));
        var ticket = new Ticket
        {
            AuthorId = 1,
            EquipmentId = 1,
            Title = "Не включается монитор",
            Description = "Нет индикации питания.",
            Priority = Priority.High
        };

        // Act
        var id = await sut.CreateTicketAsync(ticket);

        // Assert
        id.Should().Be(1);
        ticketRepo.Storage.Should().ContainSingle(t => t.Status == Status.New && t.CreatedAt == FixedNow);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2000)]
    public async Task CreateTicket_DescriptionWithinBoundary_Succeeds(int descriptionLength)
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));
        var ticket = new Ticket
        {
            AuthorId = 1,
            EquipmentId = 1,
            Title = "Проверка граничной длины описания",
            Description = new string('A', descriptionLength),
            Priority = Priority.Normal
        };

        // Act
        var id = await sut.CreateTicketAsync(ticket);

        // Assert
        id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateTicket_EmptyTitle_ThrowsDomainException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));
        var ticket = new Ticket { AuthorId = 1, EquipmentId = 1, Title = "   ", Priority = Priority.Normal };

        // Act
        Func<Task> act = () => sut.CreateTicketAsync(ticket);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*Title*");
    }

    [Fact]
    public async Task CreateTicket_DescriptionExceeds2000Chars_ThrowsDomainException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));
        var ticket = new Ticket
        {
            AuthorId = 1,
            EquipmentId = 1,
            Title = "Слишком длинное описание",
            Description = new string('X', 2001),
            Priority = Priority.Normal
        };

        // Act
        Func<Task> act = () => sut.CreateTicketAsync(ticket);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*Description*2000*");
    }

    [Fact]
    public async Task CreateTicket_UnknownPriority_ThrowsDomainException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));
        var ticket = new Ticket
        {
            AuthorId = 1,
            EquipmentId = 1,
            Title = "Неизвестный приоритет",
            Priority = (Priority)42
        };

        // Act
        Func<Task> act = () => sut.CreateTicketAsync(ticket);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*приоритет*");
    }

    [Fact]
    public async Task ChangeStatus_NewToInProgress_UpdatesStatusAndAppendsHistory()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.Add(new Ticket { Id = 1, Status = Status.New, CreatedAt = FixedNow.AddHours(-1) });
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));

        // Act
        await sut.ChangeStatusAsync(1, Status.InProgress, changedById: 2);

        // Assert
        ticketRepo.Storage[0].Status.Should().Be(Status.InProgress);
        ticketRepo.HistoryLog.Should().ContainSingle(h =>
            h.FromStatus == Status.New && h.ToStatus == Status.InProgress && h.ChangedById == 2);
    }

    [Theory]
    [InlineData(Status.Closed, Status.New)]
    [InlineData(Status.Closed, Status.InProgress)]
    [InlineData(Status.Cancelled, Status.New)]
    public async Task ChangeStatus_FromTerminalStatus_ThrowsDomainException(Status from, Status to)
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.Add(new Ticket { Id = 4, Status = from, CreatedAt = FixedNow.AddDays(-2) });
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));

        // Act
        Func<Task> act = () => sut.ChangeStatusAsync(4, to);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*Недопустимый переход*");
    }

    [Fact]
    public async Task ChangeStatus_ClosedToNew_ThrowsDomainException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.Add(new Ticket { Id = 4, Status = Status.Closed, CreatedAt = FixedNow.AddDays(-2) });
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));

        // Act
        Func<Task> act = () => sut.ChangeStatusAsync(4, Status.New);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*Недопустимый переход*");
    }

    [Fact]
    public async Task ChangeStatus_NonExistentTicketId_ThrowsNotFoundException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));

        // Act
        Func<Task> act = () => sut.ChangeStatusAsync(9999, Status.InProgress);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*9999*");
    }

    [Fact]
    public async Task SoftDeleteEmployee_WithoutOpenTickets_MarksIsDeletedTrue()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.Add(new Ticket { Id = 1, AssigneeId = 3, Status = Status.Closed });
        var empRepo = new FakeEmployeeRepository();
        empRepo.Storage.Add(new Employee { Id = 3, FullName = "Петров Д.С.", IsDeleted = false });
        var sut = new TicketService(ticketRepo, empRepo, clock: new FixedClock(FixedNow));

        // Act
        await sut.SoftDeleteEmployeeAsync(3);

        // Assert
        empRepo.Storage[0].IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteEmployee_WithOpenAssignedTickets_ThrowsDomainException()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.Add(new Ticket { Id = 2, AssigneeId = 2, Status = Status.InProgress });
        var empRepo = new FakeEmployeeRepository();
        empRepo.Storage.Add(new Employee { Id = 2, FullName = "Смирнова Е.В.", IsDeleted = false });
        var sut = new TicketService(ticketRepo, empRepo, clock: new FixedClock(FixedNow));

        // Act
        Func<Task> act = () => sut.SoftDeleteEmployeeAsync(2);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*незакрытые заявки*");
    }

    [Fact]
    public async Task GetStatistics_AllStatusesPresent_IncludesCancelledAndOverdueCount()
    {
        // Arrange
        var ticketRepo = new FakeTicketRepository();
        ticketRepo.Storage.AddRange(new[]
        {
            new Ticket { Id = 1, Status = Status.New, Priority = Priority.Critical, CreatedAt = FixedNow.AddHours(-5) },
            new Ticket { Id = 2, Status = Status.InProgress, Priority = Priority.Normal, CreatedAt = FixedNow.AddHours(-2) },
            new Ticket { Id = 3, Status = Status.Resolved, Priority = Priority.Low, CreatedAt = FixedNow.AddHours(-10) },
            new Ticket { Id = 4, Status = Status.Closed, Priority = Priority.Normal, CreatedAt = FixedNow.AddHours(-20), ClosedAt = FixedNow.AddHours(-10) },
            new Ticket { Id = 5, Status = Status.Cancelled, Priority = Priority.Low, CreatedAt = FixedNow.AddHours(-3) }
        });
        var sut = new TicketService(ticketRepo, clock: new FixedClock(FixedNow));

        // Act
        var stats = await sut.GetStatisticsAsync();

        // Assert
        stats.TotalTickets.Should().Be(5);
        stats.CountsByStatus.Should().ContainKey(Status.Cancelled).WhoseValue.Should().Be(1);
        stats.OverdueCount.Should().Be(1);
        stats.AverageResolutionHours.Should().Be(10.0);
    }
}
