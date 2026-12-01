using FluentAssertions;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using Xunit;

namespace HelpDesk.Tests.Unit;

public class SlaCalculatorTests
{
    [Theory]
    [InlineData(Priority.Low, 72)]
    [InlineData(Priority.Normal, 24)]
    [InlineData(Priority.High, 8)]
    [InlineData(Priority.Critical, 4)]
    public void CalculateSlaDeadline_KnownPriority_ReturnsCreatedAtPlusExpectedHours(
        Priority priority, int expectedHours)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
        var sut = new SlaCalculator();

        // Act
        var deadline = sut.CalculateSlaDeadline(createdAt, priority);

        // Assert
        deadline.Should().Be(createdAt.AddHours(expectedHours));
    }

    [Fact]
    public void CalculateSlaDeadline_Ticket42Critical_ReturnsExactPlus4Hours()
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
        var ticket = new Ticket { Id = 42, Priority = Priority.Critical, CreatedAt = createdAt };
        var sut = new SlaCalculator();

        // Act
        var deadline = sut.CalculateSlaDeadline(ticket);

        // Assert
        deadline.Should().Be(createdAt.AddHours(4));
    }

    [Theory]
    [InlineData(239, false)] // 3:59 — в срок
    [InlineData(240, false)] // 4:00 — ровно на границе (в срок)
    [InlineData(241, true)]  // 4:01 — просрочена
    public void IsOverdue_CriticalBoundaryMinutes_ReturnsExpectedFlag(int elapsedMinutes, bool expectedOverdue)
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
        var nowUtc = createdAt.AddMinutes(elapsedMinutes);
        var ticket = new Ticket
        {
            Id = 10,
            Priority = Priority.Critical,
            Status = Status.InProgress,
            CreatedAt = createdAt
        };
        var sut = new SlaCalculator();

        // Act
        var isOverdue = sut.IsOverdue(ticket, nowUtc);

        // Assert
        isOverdue.Should().Be(expectedOverdue);
    }

    [Fact]
    public void IsOverdue_ClosedTicketAfterDeadline_ReturnsFalse()
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
        var ticket = new Ticket
        {
            Id = 11,
            Priority = Priority.Critical,
            Status = Status.Closed,
            CreatedAt = createdAt
        };
        var sut = new SlaCalculator();

        // Act
        var isOverdue = sut.IsOverdue(ticket, createdAt.AddHours(100));

        // Assert
        isOverdue.Should().BeFalse();
    }

    [Fact]
    public void CalculateSlaDeadline_UnknownPriority_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var createdAt = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
        var sut = new SlaCalculator();

        // Act
        Action act = () => sut.CalculateSlaDeadline(createdAt, (Priority)999);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("*приоритет*");
    }
}
