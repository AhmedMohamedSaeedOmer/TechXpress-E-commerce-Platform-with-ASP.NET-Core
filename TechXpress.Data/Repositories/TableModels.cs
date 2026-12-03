namespace TechXpress.Data.Repositories;

// What a server-side DataTable asks for.
public record TableQuery(string? Search, int Start, int Length, string SortColumn = "id", bool Descending = false);

public record TableResult<T>(IReadOnlyList<T> Items, int Total, int Filtered);

public record CategoryRow(int Id, string Name, string? Description, int ProductCount);
