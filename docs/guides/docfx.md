# Generate and maintain DocFX documentation

On Windows with the .NET 10 SDK, run `.\scripts\gen-docfx.bat` from the repository root. You can also launch it using its full path from another directory. Open [http://localhost:8080](http://localhost:8080) once DocFX starts serving, and press **Ctrl+C** to stop the server.

To run the same steps manually, use these commands from the repository root:

```powershell
dotnet tool restore
dotnet build src/MovieApi/MovieApi.csproj --configuration Release -p:GenerateDocumentationFile=true -p:NoWarn=1591
dotnet docfx docs/docfx.json
dotnet docfx serve docs/_site
```

The tool version is pinned in `.config/dotnet-tools.json`. Build the host first so the SDK compiles Razor and writes XML documentation for the host, Core, Data, Presentation, Service.Contracts and Services assemblies. DocFX reads those compiled outputs and generates API metadata into `docs/api/` and HTML into `docs/_site/`.

On a pull request, add `gen-docfx`, open the **DocFX** Actions run, and download **movieapi-docfx** under **Artifacts**. Extract it before serving the site locally.

In the Development environment, open `/swagger` and select Movie API v1 or v2. The OpenAPI generator uses the same C# XML comments as DocFX for operation summaries and schema descriptions. Update the comments on controller actions and DTOs to change the text in both places.

Updates to `main` generate the same artifact and deploy the [public DocFX site](https://rakivojoy.github.io/ReEducation-MovieApi/). Check **Actions → DocFX** for the deployment result.

Put contributor articles in `docs/guides/` and add them to `docs/guides/toc.yml`. Add architecture articles to `docs/architecture/toc.yml`. Each section's table of contents becomes its sidebar, and `docs/toc.yml` defines the top navigation. Link to another article with a relative Markdown link. Use `<xref:MovieApi.Data.CastAssignmentRepository>` to link to a generated type.

After changing API filters, move stale generated files out of `docs/api/` and `docs/_site/` before rebuilding. Check `api/toc.yml` and `_site/xrefmap.yml` under `docs/` for the expected service types and absence of migration namespaces.

The namespace links on contract pages include `MovieApi.Service`, which has no types of its own. DocFX maps `docs/reference/MovieApi.Service.md` into the API output to complete that path. Keep this source outside the generated folders.

If an article is missing, check the content glob and TOC. If a type is missing, check `docs/api-filter.yml` and the generated metadata first. For an unresolved cross-reference, compare the link target with the UID in the generated YAML. Edit the Markdown or C# source for the fix.

## Add a screenshot to a guide

Save a PNG, JPG, JPEG, WebP or GIF under `docs/guides/images/`. Choose a descriptive filename and remove private information before committing. From a guide in `docs/guides/`, use a relative link like this example.

```markdown
![The test expects a page size of 100 when I request 200](images/page-size-test.png)
```

Commit the image with the Markdown file. Preview the page in DocFX before publishing.
