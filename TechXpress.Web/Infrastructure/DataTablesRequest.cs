using TechXpress.Data.Repositories;

namespace TechXpress.Web.Infrastructure;

// Reads the query string that jQuery DataTables sends in server-side mode:
// draw, start, length, search[value], order[0][column], order[0][dir], columns[i][data]
public static class DataTablesRequest
{
    public static (int Draw, TableQuery Query) Parse(HttpRequest request)
    {
        int ReadInt(string key, int fallback) =>
            int.TryParse(request.Query[key].ToString(), out var value) ? value : fallback;

        var draw = ReadInt("draw", 1);
        var start = ReadInt("start", 0);
        var length = ReadInt("length", 10);

        var search = request.Query["search[value]"].ToString();
        var columnIndex = ReadInt("order[0][column]", 0);
        var sortColumn = request.Query[$"columns[{columnIndex}][data]"].ToString();
        var descending = string.Equals(
            request.Query["order[0][dir]"].ToString(), "desc", StringComparison.OrdinalIgnoreCase);

        return (draw, new TableQuery(
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            start, length, sortColumn, descending));
    }
}
