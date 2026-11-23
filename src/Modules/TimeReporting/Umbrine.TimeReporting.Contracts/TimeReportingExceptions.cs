namespace Umbrine.TimeReporting.Contracts;

public sealed class TimeEntryNotFoundException : Exception;

public sealed class TimeEntryConflictException : Exception;

public sealed class TimeReportingLinkRequiredException : Exception;

public sealed class TimeReportingValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
