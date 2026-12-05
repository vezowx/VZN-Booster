using Xunit;
using VznBooster.Core.Logging;
using VznBooster.Core.Networking;

namespace VznBooster.Core.Tests;

public class NetshResetAnalyzerTests
{
    private const string Denied = "Access is denied.";

    private static OperationLogEntry Entry(OperationResult result, int? exit, string? stdout, OperationFailure? failure = null, string? stderr = null) =>
        new(Guid.NewGuid(), DateTimeOffset.UtcNow, "Network", "net.ip-reset", "netsh.exe", ["int", "ip", "reset"],
            exit, stdout, stderr, TimeSpan.FromSeconds(2), result, false, null, false, failure);

    // Typical Windows 10/11 output when one protected NSI key cannot be reset.
    private const string TypicalExitCode1 = """
        Resetting Compartment Forwarding, OK!
        Resetting Compartment, OK!
        Resetting Control Protocol, OK!
        Resetting Echo Sequence Request, OK!
        Resetting Global, OK!
        Resetting Interface, OK!
        Resetting Anycast Address, OK!
        Resetting Multicast Address, OK!
        Resetting Unicast Address, OK!
        Resetting Neighbor, OK!
        Resetting Path, OK!
        Resetting Potential, OK!
        Resetting Prefix Policy, OK!
        Resetting Proxy Neighbor, OK!
        Resetting Route, OK!
        Resetting Site Prefix, OK!
        Resetting Subinterface, OK!
        Resetting Wakeup Pattern, OK!
        Resetting Resolve Neighbor, OK!
        Resetting , failed.
        Access is denied.

        Resetting , OK!
        Restart the computer to complete this action.
        """;

    [Fact]
    public void Exit_code_1_with_one_access_denied_line_is_partial_success_not_failure()
    {
        var d = NetshResetAnalyzer.Analyze(Entry(OperationResult.Failed, 1, TypicalExitCode1, OperationFailure.NonZeroExit), Denied);
        Assert.Equal(FixStatus.PartialSuccess, d.Status);
        Assert.True(d.AccessDeniedReported);
        Assert.Single(d.Steps, s => !s.Ok);
        Assert.Equal(20, d.Steps.Count(s => s.Ok));
        Assert.Contains("Restart", d.Detail);
    }

    [Fact]
    public void Exit_code_0_with_all_ok_is_success()
    {
        var d = NetshResetAnalyzer.Analyze(Entry(OperationResult.Success, 0, "Resetting Global, OK!\nResetting Interface, OK!\nRestart the computer to complete this action."), Denied);
        Assert.Equal(FixStatus.Success, d.Status);
    }

    [Fact]
    public void Only_failures_with_access_denied_is_access_denied()
    {
        var d = NetshResetAnalyzer.Analyze(Entry(OperationResult.Failed, 1, "Resetting Global, failed.\nAccess is denied.", OperationFailure.NonZeroExit), Denied);
        Assert.Equal(FixStatus.AccessDenied, d.Status);
    }

    [Fact]
    public void Localized_output_is_understood()
    {
        const string pt = "Redefinindo Global, OK!\nRedefinindo Interface, OK!\nRedefinindo , falha.\nAcesso negado.\n";
        var d = NetshResetAnalyzer.Analyze(Entry(OperationResult.Failed, 1, pt, OperationFailure.NonZeroExit), "Acesso negado.");
        Assert.Equal(FixStatus.PartialSuccess, d.Status);
        Assert.True(d.AccessDeniedReported);
    }

    [Fact]
    public void Unrecognized_output_with_error_code_is_failure_with_exit_code()
    {
        var d = NetshResetAnalyzer.Analyze(Entry(OperationResult.Failed, 1, "The following command was not found: int ip reset.", OperationFailure.NonZeroExit), Denied);
        Assert.Equal(FixStatus.Failed, d.Status);
        Assert.Contains("exit code 1", d.Headline);
    }

    [Theory]
    [InlineData(OperationFailure.NotElevated, FixStatus.NotElevated)]
    [InlineData(OperationFailure.MissingExecutable, FixStatus.MissingExecutable)]
    [InlineData(OperationFailure.TimedOut, FixStatus.TimedOut)]
    [InlineData(OperationFailure.Cancelled, FixStatus.Cancelled)]
    [InlineData(OperationFailure.NotConfirmed, FixStatus.NotConfirmed)]
    public void Failure_kinds_map_to_distinct_statuses(OperationFailure failure, FixStatus expected)
    {
        var result = failure is OperationFailure.NotElevated or OperationFailure.NotConfirmed ? OperationResult.Refused : OperationResult.Failed;
        var d = NetshResetAnalyzer.Analyze(Entry(result, null, null, failure, "x"), Denied);
        Assert.Equal(expected, d.Status);
    }
}
