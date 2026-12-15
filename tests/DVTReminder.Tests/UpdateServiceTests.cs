using DVTReminder.Models;
using DVTReminder.Updates;

namespace DVTReminder.Tests;

/// <summary>
/// The update service's logic that takes plain values (issue 11): what a check's answer leaves in the settings,
/// when a version found earlier is still offered, the sentence for each failure, and the release notes as plain text.
/// </summary>
public sealed class UpdateServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private static UpdateCheckResult Result(UpdateOutcome outcome, string version = "1.5.0") =>
        new(outcome, outcome is UpdateOutcome.NoRelease or UpdateOutcome.Failed ? null : new UpdateInfo { Version = version },
            outcome == UpdateOutcome.Failed ? new UpdateFailure(UpdateProblem.NoAnswer) : null);

    [Theory]
    [InlineData(UpdateOutcome.Available, "1.5.0")]
    [InlineData(UpdateOutcome.Required, "1.5.0")]
    [InlineData(UpdateOutcome.UpToDate, "")]
    [InlineData(UpdateOutcome.NoRelease, "")]
    public void Record_KeepsTheNewerVersionOrNone(UpdateOutcome outcome, string expected)
    {
        var updates = new UpdateSettings { AvailableVersion = "1.4.9" };
        UpdateService.Record(updates, Result(outcome), Now);
        Assert.Equal(expected, updates.AvailableVersion);
        Assert.Equal(Now, updates.LastCheckUtc);
    }

    [Fact]
    public void Record_LeavesEverythingAfterAFailedCheck()
    {
        var updates = new UpdateSettings { AvailableVersion = "1.5.0" };
        UpdateService.Record(updates, Result(UpdateOutcome.Failed), Now);
        Assert.Equal("1.5.0", updates.AvailableVersion);
        Assert.Null(updates.LastCheckUtc);
    }

    [Theory]
    [InlineData("1.5.0", "1.4.1", "1.5.0")]
    [InlineData("1.4.1", "1.4.1", null)]
    [InlineData("1.4.0", "1.4.1", null)]
    [InlineData("", "1.4.1", null)]
    [InlineData("not a version", "1.4.1", null)]
    public void NewerVersion_OffersOnlyAVersionAboveThisOne(string found, string current, string? expected) =>
        Assert.Equal(expected, UpdateService.NewerVersion(new UpdateSettings { AvailableVersion = found }, SemanticVersion.Parse(current)));

    [Fact]
    public void Describe_HasASentenceForEveryProblem()
    {
        foreach (var problem in Enum.GetValues<UpdateProblem>())
        {
            var text = UpdateService.Describe(new UpdateFailure(problem, 404L, "Not Found"));
            Assert.False(string.IsNullOrWhiteSpace(text), problem.ToString());
            Assert.NotEqual(problem.ToString(), text);
        }
    }

    [Fact]
    public void Describe_PutsTheValuesIn()
    {
        Assert.Equal("The release is signed with a key this version doesn't know (dvt-2099-1).",
            UpdateService.Describe(new UpdateFailure(UpdateProblem.UnknownKey, "dvt-2099-1")));
        Assert.Equal("The update server answered with an error (500).",
            UpdateService.Describe(new UpdateFailure(UpdateProblem.ServerStatus, 500, "")));
        Assert.Equal(string.Empty, UpdateService.Describe(null));
    }

    [Fact]
    public void PlainNotes_TakesOutHeadingAndBoldMarks()
    {
        var notes = "### Added\n\n- **Five new exercises** - Seated Ankle Pumps.\r\n- __Choose who__ does them.";
        Assert.Equal(string.Join(Environment.NewLine, "Added", "", "- Five new exercises - Seated Ankle Pumps.", "- Choose who does them."),
            UpdateService.PlainNotes(notes));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void PlainNotes_IsEmptyWithoutNotes(string? notes) => Assert.Equal(string.Empty, UpdateService.PlainNotes(notes));

    [Fact]
    public void TheBuiltInKeyIsAP256PublicKey()
    {
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(UpdateConfig.PublicKeys["dvt-2026-1"]);
        Assert.Equal(256, key.KeySize);
    }
}
