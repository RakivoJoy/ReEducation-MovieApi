# Practice pagination

Run the app in Development against a migrated development or disposable database. From the repository root, seed the database the app uses.

```powershell
sqlcmd -S lpc:localhost -E -C -b -d MovieApiDev -i scripts/sql/seed-pagination-practice.sql
```

For a separate database, pass its name to `sqlcmd -d` and set `ConnectionStrings__MovieApi` for the app. The script inserts missing practice movies only. The current dataset contains 100 movies titled `Pagination practice 001` through `Pagination practice 100`. All 100 are Drama movies from 2090 and 12 also have Documentary. A database seeded with the previous 101-row version can still contain that extra movie. Use a fresh disposable database when comparing exact counts.

## Blazor catalog

| Action | Expected result |
| --- | --- |
| Open `/movies` and search for `Pagination practice`. | The first of ten pages shows 10 movies, starting with `Pagination practice 001`. |
| Go to the last page. | Page 10 shows movies 091 through 100. Next is disabled. |
| Sort by title descending. | Movie 100 comes first when you return to the first page. |
| From a later page, search for `Pagination practice 100`. | The search starts on page 1 and shows one movie. Opening it shows the movie details. |

## API pagination

In Swagger, send the requests below. Read the metadata in the `X-Pagination` response header. [ADR 03](../ADR/ADR-03-Pagination-Metadata.md) explains the response format.

| Request | Expected result |
| --- | --- |
| `GET /api/movies?genre=Drama&year=2090` | HTTP 200, 10 items on page 1, 100 total, 10 pages. |
| `GET /api/movies?genre=Documentary&year=2090&page=2` | HTTP 200, 2 items on page 2, 12 total. |
| `GET /api/movies?genre=Drama&year=2090&pageSize=110` | HTTP 200, 100 items, effective page size 100. |
| `GET /api/movies?genre=Drama&year=2090&page=2&pageSize=110` | HTTP 200, empty array, effective page size 100, 100 total. |
| `GET /api/movies?genre=Drama&year=2090&pageSize=100&page=2` | HTTP 200, empty array on page 2, 100 total. |
| `GET /api/movies?page=0` | HTTP 400 with a validation error. |

The automated movie pagination tests use 101 unique titles to check ordering and the one-item second page at the size cap.
