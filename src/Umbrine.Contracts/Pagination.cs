namespace Umbrine.Contracts;

// Zero-based pages. Filtering and a deterministic ordering precede Skip/Take.
public sealed record PageRequest(int PageIndex = 0, int PageSize = 25)
{
    public int Offset
    {
        get
        {
            if (PageIndex is < 0 or > 100000 || PageSize is < 1 or > 100)
                throw new InvalidPageException();
            return checked(PageIndex * PageSize);
        }
    }
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageIndex,
    int PageSize,
    int TotalCount
);

public sealed class InvalidPageException : Exception;
