using FluentAssertions;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using Xunit;

namespace HelpDesk.Tests.Unit;

public class StatusTransitionValidatorTests
{
    [Theory]
    [InlineData(Status.New, Status.InProgress)]
    [InlineData(Status.New, Status.Cancelled)]
    [InlineData(Status.InProgress, Status.Resolved)]
    [InlineData(Status.InProgress, Status.Cancelled)]
    [InlineData(Status.Resolved, Status.Closed)]
    public void IsTransitionAllowed_ValidTransition_ReturnsTrue(Status from, Status to)
    {
        // Arrange
        var sut = new StatusTransitionValidator();

        // Act
        var allowed = sut.IsTransitionAllowed(from, to);

        // Assert
        allowed.Should().BeTrue();
    }

    public static IEnumerable<object[]> InvalidTransitions => new[]
    {
        new object[] { Status.New, Status.New },
        new object[] { Status.New, Status.Resolved },
        new object[] { Status.New, Status.Closed },
        new object[] { Status.InProgress, Status.New },
        new object[] { Status.InProgress, Status.InProgress },
        new object[] { Status.InProgress, Status.Closed },
        new object[] { Status.Resolved, Status.New },
        new object[] { Status.Resolved, Status.InProgress },
        new object[] { Status.Resolved, Status.Resolved },
        new object[] { Status.Resolved, Status.Cancelled },
        new object[] { Status.Closed, Status.New },
        new object[] { Status.Closed, Status.InProgress },
        new object[] { Status.Closed, Status.Resolved },
        new object[] { Status.Closed, Status.Closed },
        new object[] { Status.Closed, Status.Cancelled },
        new object[] { Status.Cancelled, Status.New },
        new object[] { Status.Cancelled, Status.InProgress },
        new object[] { Status.Cancelled, Status.Resolved },
        new object[] { Status.Cancelled, Status.Closed },
        new object[] { Status.Cancelled, Status.Cancelled }
    };

    [Theory]
    [MemberData(nameof(InvalidTransitions))]
    public void IsTransitionAllowed_InvalidTransition_ReturnsFalse(Status from, Status to)
    {
        // Arrange
        var sut = new StatusTransitionValidator();

        // Act
        var allowed = sut.IsTransitionAllowed(from, to);

        // Assert
        allowed.Should().BeFalse();
    }
}
