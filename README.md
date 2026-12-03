# BdoOptimizer

## Database setup

Run `docker compose up --build` to start the API and PostgreSQL. The API applies
EF Core migrations on startup and exposes Swagger at `http://localhost:8080/swagger`
in the development environment.

The initial migration is for a new, empty database. A database previously created
with `EnsureCreated` does not have migration history and cannot be upgraded by
simply starting this version. Back up any existing data first, then configure a
new empty PostgreSQL database and import the data after applying the migration.
Do not delete an existing Docker volume unless its data is no longer needed.

To develop locally with the .NET 8 SDK, configure the
`ConnectionStrings__DefaultConnection` environment variable, then run:

```sh
dotnet tool restore
dotnet build
dotnet test
dotnet ef database update --project src
```

The migration creates `Items`, `Recipes`, and `RecipeIngredients`, including
their foreign keys and positive-quantity constraints. Item IDs are supplied by
the application, and market prices may be unknown.

## Import market data

Docker Compose mounts the repository's `market.json` read-only into the API
container. The importer maps each entry in its top-level `items` object to an
`Item`: `main_key` is the ID (with the object key as fallback), `name` falls
back to `backup_name`, and the price comes from the `sub_key: 0` listing.
Missing or non-positive base prices are stored as null. Other enhancement-level
listings are not imported.

Run the sync after starting the services:

```sh
curl -X POST http://localhost:8080/api/market/sync
```

The endpoint inserts new items and updates changed names/prices; repeated calls
are safe, and items absent from the source are not deleted. The response reports
`added`, `updated`, and `skipped` counts. Preview the source at
`http://localhost:8080/api/market/preview`.

## CRUD API

Item routes: `GET /api/items` (optional `name`, `page`, `pageSize`),
`GET /api/items/{id}`, `POST /api/items`, `PUT /api/items/{id}`, and
`DELETE /api/items/{id}`. Create items with a positive BDO item ID, name,
optional description, and nullable price. Updating an item replaces its name,
description, and price; the price timestamp changes only when the price changes.
An item referenced as an output or ingredient cannot be deleted (409).

Recipe routes: `GET /api/recipes` (optional `page`, `pageSize`),
`GET /api/recipes/{id}`, `POST /api/recipes`, `PUT /api/recipes/{id}`, and
`DELETE /api/recipes/{id}`. Search recipes across their output item and
ingredients with `GET /api/recipes/search?name=beer&ingredientItemId=123`.
Search accepts optional `name`, `ingredientItemId`, `page`, and `pageSize`
filters and returns item prices, ingredient cost, output value, and estimated
profit (null when the needed market prices are missing). A recipe body looks
like:

```json
{
  "name": "Example recipe",
  "outputItemId": 1,
  "outputQuantity": 1,
  "craftExp": 0,
  "fromStation": false,
  "ingredients": [{"itemId": 2, "quantity": 3}]
}
```

Referenced items must already exist. Ingredient IDs must be unique and cannot
match the output item; quantities must be positive. Recipe PUT replaces the full
ingredient list atomically. Use `GET`, `PUT`, or `DELETE` on
`/api/recipes/{id}/ingredients/{itemId}` to read, add/update, or remove one
ingredient; PUT accepts `{"quantity": 3}`. The last ingredient cannot be
removed. Recipe writes use serializable transactions; concurrent conflicts may
return 409 and can be retried. Page numbers start at 1, and page sizes are 1–100
(default 20).
