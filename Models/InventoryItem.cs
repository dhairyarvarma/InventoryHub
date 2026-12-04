namespace InventoryHub.Models;

public sealed record InventoryItem(
    Guid Id,
    string Sku,
    string Name,
    int Quantity,
    decimal UnitPrice,
    DateTimeOffset UpdatedAt);

public sealed class InventoryItemRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(32, MinimumLength = 2)]
    public string Sku { get; init; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(120, MinimumLength = 2)]
    public string Name { get; init; } = "";

    [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
    public int Quantity { get; init; }

    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "0", "1000000000")]
    public decimal UnitPrice { get; init; }
}

public sealed record PageResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public sealed record ApiError(string Code, string Message, Dictionary<string, string[]>? Details = null);

public sealed record ApiResponse<T>(T? Data, ApiError? Error)
{
    public static ApiResponse<T> Success(T data) => new(data, null);
    public static ApiResponse<T> Failure(string code, string message, Dictionary<string, string[]>? details = null)
        => new(default, new ApiError(code, message, details));
}
