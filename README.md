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

## CRUD API

Item routes: `GET /api/items` (optional `name`, `page`, `pageSize`),
`GET /api/items/{id}`, `POST /api/items`, `PUT /api/items/{id}`, and
`DELETE /api/items/{id}`. Create items with a positive BDO item ID, name,
optional description, and nullable price. Updating an item replaces its name,
description, and price; the price timestamp changes only when the price changes.
An item referenced as an output or ingredient cannot be deleted (409).

Recipe routes: `GET /api/recipes` (optional `page`, `pageSize`),
`GET /api/recipes/{id}`, `POST /api/recipes`, `PUT /api/recipes/{id}`, and
`DELETE /api/recipes/{id}`. A recipe body looks like:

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
