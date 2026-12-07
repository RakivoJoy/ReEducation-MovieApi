# Walk through the Blazor movie catalog

Start MovieAPI using the HTTPS profile from the repository root.

```powershell
dotnet run --project src/MovieApi --launch-profile https
```

Open `https://localhost:7062/movies`. On a fresh local SQL Server database the Development profile applies the migrations and loads the demo catalog. Browse, search, and open a detail page before [configuring Entra sign-in](blazor-entra.md).

## Follow a catalog request

1. In `Program.cs`, find `AddRazorComponents` and `MapRazorComponents<App>`. The first registers the component services. The second discovers the routes and uses `App.razor` as the HTML document.
2. In `Movies.razor`, `@page "/movies"` defines the route and `SupplyParameterFromQuery` reads `q` from the URL. Search for part of a title, then reload the URL to see that it carries the search.
3. Open a movie and follow `MovieDetails.razor`. ASP.NET Core binds the ID to the component parameter, then Blazor calls `OnParametersSetAsync`. The component and API share the [catalog service](xref:MovieApi.Services.MovieCatalog) so both read the same details.

## Follow an editor submission

1. In `CreateMovie.razor`, look for `@attribute [Authorize(...)]`. The server validates the session and editor role before rendering the form or processing its POST.
2. The named `EditForm` supplies an antiforgery token and the framework binds submitted values to the property marked with `SupplyParameterFromForm`. `MovieFields.razor` uses input components to bind fields and display validation messages. Try leaving the title blank after signing in as an editor.
3. A valid submission calls the catalog service and redirects to the result page. Edit uses the same inputs and starts with stored values. Delete displays a confirmation on GET and changes the database only after an authorized POST.
4. An external API client sends its own Entra access token. The API validates the token for its own audience and checks both the delegated scope and editor role. A signed-in browser editor uses the cookie policy for Blazor pages.

## Follow an interactive grid update

`CatalogGrid.razor` uses `InteractiveServer`. ASP.NET Core sends the initial HTML, then Blazor opens a connection for events from this component. Sort by **Year** twice and watch the rows reorder in the same page. The grid's provider receives the chosen sort, row offset, and page size. It creates a new EF Core scope per request and applies filtering, ordering, and paging in SQL Server. With more than ten matching movies, go to the second page and submit a new title search to see page one again.

## Read the exercise one commit at a time

The archived learning backlog lives in `docs/backlog/archive/TODO-BLAZOR.md`. Pick an item and look up its commit.

```powershell
git log --oneline --grep='^BLAZOR-10 '
git show <commit-hash>
```

Start with BLAZOR-01 for routing, BLAZOR-10 for form submission, or BLAZOR-20 for server interactivity. Run `dotnet test MovieApi.slnx` to verify the app against disposable SQL Server test databases. Use the [Entra configuration guide](blazor-entra.md) for the live sign-in, sign-out, role, and bearer-token checks.
