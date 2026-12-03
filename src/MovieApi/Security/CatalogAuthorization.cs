namespace MovieApi.Security;

internal static class CatalogAuthorization
{
    internal const string BrowserEditorPolicy = "BrowserCatalogEditor";
    internal const string ApiEditorPolicy = "ApiCatalogEditor";
    internal const string EditorRole = "Catalog.Editor";
    internal const string WriteScope = "Catalog.Write";
}
