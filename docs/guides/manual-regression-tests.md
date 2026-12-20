# Manual regression checklist

Run the app in Development against a migrated development or disposable database. Follow the [pagination practice guide](pagination-practice.md) for the Blazor and API page checks.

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

Send `PATCH /api/movies/{id}` with `Content-Type: application/json-patch+json` and a [moderator or admin session and X-CSRF-TOKEN](demo-accounts.md). The body is a nonempty JSON Patch array. Use `replace` with these case-sensitive paths.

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
