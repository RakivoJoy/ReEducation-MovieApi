# Generate and maintain DocFX documentation

This site publishes Markdown, navigation and [Mermaid diagrams](mermaid.md). The React application runs independently. The [frontend comments guide](frontend-comments.md) covers source documentation for the editor. This configuration has no API metadata step.

## Build and preview

Use the .NET 10 SDK for this workflow. Run these commands from the repository root. The local tool manifest in `.config/dotnet-tools.json` pins DocFX.

```powershell
dotnet tool restore
dotnet docfx docfx.json
dotnet docfx serve docs/_site
```

Check the build output for warnings and errors. Open [the local site](http://localhost:8080), follow **Guides** to the EALC cycle and check the diagrams, links and sidebar. Stop the server with Ctrl+C. A successful build verifies page generation. The browser renders Mermaid separately.

## Maintain the site

1. Put new guides under `docs/guides/` and register each page in `docs/guides/toc.yml`. Use `docs/toc.yml` for top navigation and `docs/index.md` for the landing page.
2. Link to source Markdown with relative paths. The content list in `docfx.json` includes the README, working agreement and ICE template so their links resolve. Review that list before publishing. Backlogs are excluded by default.
3. Keep the README and home page diagrams in sync. Check headings and incoming links after a rename. If a guide is missing, check both the content patterns and the navigation entry.
4. Rebuild and record the result in the documentation ticket. Edit the sources only. The generated `docs/_site/` directory is ignored by Git.

## Add an image to a guide

Ask for explicit permission before taking screenshots. Describe the capture and storage location first. Keep unrelated windows, personal information and secrets out of the image.

Save approved images under `docs/guides/images/`. Use a descriptive filename and meaningful alternative text. For example, `![Keyboard focus on the course filter](images/course-filter-focus.png)`. Commit the image with the article and check the preview.
