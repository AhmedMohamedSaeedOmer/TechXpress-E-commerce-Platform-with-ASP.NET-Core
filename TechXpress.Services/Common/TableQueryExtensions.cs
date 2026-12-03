using TechXpress.Data.Repositories;

namespace TechXpress.Services.Common;

public static class TableQueryExtensions
{
    private const int MaxLength = 100;

    // Keeps whatever the browser sent inside safe limits.
    public static TableQuery Normalize(this TableQuery q) => q with
    {
        Start = Math.Max(0, q.Start),
        Length = q.Length < 1 ? 10 : Math.Min(q.Length, MaxLength),
        SortColumn = string.IsNullOrWhiteSpace(q.SortColumn) ? "id" : q.SortColumn
    };
}
