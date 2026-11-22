namespace Umbrine.Handbook.Contracts;

public sealed class HandbookPageNotFoundException() : Exception("Handbook page not found.");

public sealed class HandbookValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class HandbookConflictException(string code = "record.conflict") : Exception(code)
{
    public string Code { get; } = code;
}
