using System.ComponentModel.DataAnnotations;
using InventoryHub.Models;
using InventoryHub.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<InventoryStore>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/items", (HttpRequest request, InventoryStore store) =>
{
    var search = request.Query["search"].ToString();
    if (!int.TryParse(request.Query["page"], out var page)) page = 1;
    if (!int.TryParse(request.Query["pageSize"], out var pageSize)) pageSize = 10;
    if (page < 1 || pageSize is < 1 or > 50)
        return Results.BadRequest(ApiResponse<PageResult<InventoryItem>>.Failure(
            "invalid_paging", "Page must be positive and pageSize must be between 1 and 50."));

    return Results.Ok(ApiResponse<PageResult<InventoryItem>>.Success(store.Search(search, page, pageSize)));
});

app.MapGet("/api/items/{id:guid}", (Guid id, InventoryStore store) =>
{
    var item = store.Get(id);
    return item is null
        ? Results.NotFound(ApiResponse<InventoryItem>.Failure("not_found", "Inventory item was not found."))
        : Results.Ok(ApiResponse<InventoryItem>.Success(item));
});

app.MapPost("/api/items", (InventoryItemRequest request, InventoryStore store) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
        return Results.BadRequest(ApiResponse<InventoryItem>.Failure("validation_failed", "Check the submitted fields.", errors));

    var item = store.Create(request);
    return item is null
        ? Results.Conflict(ApiResponse<InventoryItem>.Failure("sku_conflict", "That SKU is already in use."))
        : Results.Created($"/api/items/{item.Id}", ApiResponse<InventoryItem>.Success(item));
});

app.MapPut("/api/items/{id:guid}", (Guid id, InventoryItemRequest request, InventoryStore store) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
        return Results.BadRequest(ApiResponse<InventoryItem>.Failure("validation_failed", "Check the submitted fields.", errors));

    var result = store.Update(id, request);
    return result switch
    {
        UpdateResult.NotFound => Results.NotFound(ApiResponse<InventoryItem>.Failure("not_found", "Inventory item was not found.")),
        UpdateResult.SkuConflict => Results.Conflict(ApiResponse<InventoryItem>.Failure("sku_conflict", "That SKU is already in use.")),
        _ => Results.Ok(ApiResponse<InventoryItem>.Success(store.Get(id)!))
    };
});

app.MapDelete("/api/items/{id:guid}", (Guid id, InventoryStore store) =>
    store.Delete(id)
        ? Results.Ok(ApiResponse<object>.Success(new { id }))
        : Results.NotFound(ApiResponse<object>.Failure("not_found", "Inventory item was not found.")));

app.MapFallbackToFile("index.html");
app.Run();

static Dictionary<string, string[]> Validate(InventoryItemRequest request)
{
    var normalized = new InventoryItemRequest
    {
        Sku = request.Sku?.Trim() ?? "", Name = request.Name?.Trim() ?? "",
        Quantity = request.Quantity, UnitPrice = request.UnitPrice
    };
    var results = new List<ValidationResult>();
    Validator.TryValidateObject(normalized, new ValidationContext(normalized), results, validateAllProperties: true);
    return results.SelectMany(result => result.MemberNames.DefaultIfEmpty("request")
            .Select(member => (member, message: result.ErrorMessage ?? "Invalid value.")))
        .GroupBy(item => item.member)
        .ToDictionary(group => group.Key, group => group.Select(item => item.message).ToArray());
}
