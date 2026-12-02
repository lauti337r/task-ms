using TaskTracker.Domain.Tasks;

namespace TaskTracker.Domain.Tests;

public class TaskRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CheckTitle_WhenMissing_ReturnsError(string? title)
    {
        TaskRules.CheckTitle(title).Should().Be("Title is required.");
    }

    [Fact]
    public void CheckTitle_AtMaxLength_IsValid()
    {
        TaskRules.CheckTitle(new string('a', TaskRules.TitleMaxLength)).Should().BeNull();
    }

    [Fact]
    public void CheckTitle_OverMaxLength_ReturnsError()
    {
        TaskRules.CheckTitle(new string('a', TaskRules.TitleMaxLength + 1))
            .Should().Be("Title must be at most 100 characters.");
    }

    [Fact]
    public void CheckTitle_SurroundingWhitespace_DoesNotCountTowardsLength()
    {
        var title = "  " + new string('a', TaskRules.TitleMaxLength) + "  ";

        TaskRules.CheckTitle(title).Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CheckDescription_WhenEmpty_IsValid(string? description)
    {
        TaskRules.CheckDescription(description).Should().BeNull();
    }

    [Fact]
    public void CheckDescription_AtMaxLength_IsValid()
    {
        TaskRules.CheckDescription(new string('d', TaskRules.DescriptionMaxLength)).Should().BeNull();
    }

    [Fact]
    public void CheckDescription_OverMaxLength_ReturnsError()
    {
        TaskRules.CheckDescription(new string('d', TaskRules.DescriptionMaxLength + 1))
            .Should().Be("Description must be at most 500 characters.");
    }

    [Fact]
    public void CheckDueDate_WhenNull_IsValid()
    {
        TaskRules.CheckDueDate(null, new DateOnly(2026, 3, 10)).Should().BeNull();
    }

    [Fact]
    public void CheckDueDate_Today_IsValid()
    {
        var today = new DateOnly(2026, 3, 10);

        TaskRules.CheckDueDate(today, today).Should().BeNull();
    }

    [Fact]
    public void CheckDueDate_Yesterday_ReturnsError()
    {
        var today = new DateOnly(2026, 3, 10);

        TaskRules.CheckDueDate(today.AddDays(-1), today)
            .Should().Be("Due date cannot be in the past.");
    }

    [Theory]
    [InlineData("  Buy milk  ", "Buy milk")]
    [InlineData("Buy milk", "Buy milk")]
    public void NormalizeTitle_TrimsWhitespace(string input, string expected)
    {
        TaskRules.NormalizeTitle(input).Should().Be(expected);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  two litres ", "two litres")]
    public void NormalizeDescription_TrimsAndTurnsBlankIntoNull(string? input, string? expected)
    {
        TaskRules.NormalizeDescription(input).Should().Be(expected);
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, false, null)]
    [InlineData(TaskItemStatus.Done, true, null)]
    [InlineData(null, false, null)]
    [InlineData(null, true, "Status is required.")]
    [InlineData((TaskItemStatus)3, false, "Status must be Todo, InProgress or Done.")]
    public void CheckStatus_AllowsOnlyTheThreeStatuses(TaskItemStatus? status, bool required, string? expected)
    {
        TaskRules.CheckStatus(status, required).Should().Be(expected);
    }
}
