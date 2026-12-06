# Manual regression checklist

Use this checklist to verify movie pagination, genre editing, and partial updates. Run the app in Development against a migrated development or disposable database. The pagination counts assume the current 100-movie practice dataset.

If you still need the practice data, run this from the repository root. Replace `MovieApiDev` with the database your app uses if you configured a different one.

```powershell
sqlcmd -S lpc:localhost -E -C -b -d MovieApiDev -i scripts/sql/seed-pagination-practice.sql
```

## Blazor catalog

| Action | Expected result |
| --- | --- |
| Open `/movies` and search for `Pagination practice`. | The first page shows 10 movies, starting with `Pagination practice 001`. |
| Go to the last page. | Page 10 shows movies 091 through 100. Next is disabled. |
| Sort by title descending. | Movie 100 comes first when you return to the first page. |
| From a later page, search for `Pagination practice 100`. | The search starts on page 1 and shows one movie. Opening it shows the movie details. |

## API pagination

In Swagger, execute `GET /api/movies` with the parameters below. The response body should be a JSON array. Read totals and the effective page size in the `X-Pagination` response header.

| Query string | Expected result |
| --- | --- |
| `?genre=Drama&year=2090` | HTTP 200, 10 rows, page 1, 100 total, 10 pages. |
| `?genre=Documentary&year=2090&page=2` | HTTP 200, 2 rows, page 2, 12 total. |
| `?genre=Drama&year=2090&pageSize=110` | HTTP 200, 100 rows, effective page size 100. |
| `?genre=Drama&year=2090&pageSize=100&page=2` | HTTP 200, empty array, 100 total. |
| `?page=0` | HTTP 400 with a validation error. |

## Movie genres

1. In Swagger, use `POST /api/movies` to create a disposable movie with the body below. Expect HTTP 201 and a `Location` header. Use a unique title if you repeat the test.

   ```json
   {
     "title": "Manual genre regression",
     "year": 2091,
     "duration": 100,
     "genres": ["Drama", "Documentary"]
   }
   ```

2. Follow the `Location` URL and verify the details include both genres. Query the movie list with `year=2091` and each genre in turn. The movie ID should appear once in each result.
3. Use `PUT /api/movies/{id}` with the same body, changing the genres to `["Drama", "Unknown genre"]`. Expect HTTP 400 with a `Genres` error. Read the movie again and verify both original genres are still present.
4. Repeat the PUT with `["Drama"]`. Expect HTTP 204. Read the movie again and verify only Drama remains. Delete the disposable movie when finished.

## Movie PATCH

Send `PATCH /api/movies/{id}` with `Content-Type: application/json-patch+json` and an editor bearer token with the catalog write scope. The body is a nonempty JSON Patch array. Use `replace` with these case-sensitive paths.

| Path | Value |
| --- | --- |
| `/title`, `/year`, `/duration` | An editable movie field. |
| `/genres` | The complete array of existing genre names. |
| `/contentRating` | A supported rating or `null` to clear it. |
| `/details/synopsis`, `/details/language`, `/details/budget` | A field on the existing details record. |
| `/details` | An object containing synopsis and language, plus an optional budget that defaults to zero. This also creates details for a movie that has none. |

Use an existing movie with details in the disposable database. Send a combined update and expect HTTP 204. Read the movie back and confirm that both changes were saved.

```json
[
  { "op": "replace", "path": "/duration", "value": 105 },
  { "op": "replace", "path": "/details/synopsis", "value": "A verified synopsis." }
]
```

Send another patch with a different duration and an unsupported path such as `/reviews`. Expect HTTP 400. Read the movie back and confirm that the previous duration and synopsis are still present.
