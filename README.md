# InventoryHub

InventoryHub is a .NET 8 full-stack inventory demo. ASP.NET Core serves the browser UI and JSON API from one project; the UI supports searching, paging, adding, editing, and deleting inventory items.

## Run locally

Install the .NET 8 SDK, then run:

```bash
dotnet run
```

Open the URL printed by ASP.NET Core. Sample products are loaded at startup. This demo stores changes in memory, so they reset when the process stops.

## API and JSON contract

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `/api/items?search=&page=1&pageSize=10` | Search and page inventory |
| GET | `/api/items/{id}` | Get one item |
| POST | `/api/items` | Create an item |
| PUT | `/api/items/{id}` | Replace an item's editable fields |
| DELETE | `/api/items/{id}` | Delete an item |

Successful responses use `{ "data": ..., "error": null }`. Errors use `{ "data": null, "error": { "code": "...", "message": "...", "details": ... } }`. Create and update validate SKU, name, quantity, and price; SKUs are unique without regard to case. Page size is limited to 50.

## Integration and performance

The front end sends and receives JSON through one fetch helper, surfaces API errors, and uses the same response envelope as the back end. Search is debounced and aborts stale requests; the server snapshots inventory before filtering and returns only one page, and the browser builds each table update with a `DocumentFragment`.

## Copilot reflection

Copilot helped me connect the browser interface to the ASP.NET Core API with fetch requests and consistent error handling. It helped troubleshoot request and response handling, shape a shared JSON response envelope for successful results and errors, and refine the integration for performance with server-side paging, debounced search, cancellation of stale requests, and batched table rendering.

