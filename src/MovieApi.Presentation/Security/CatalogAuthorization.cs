namespace MovieApi.Security;

/// <summary>Defines catalog policies, roles, and scopes used by the host and API.</summary>
public static class CatalogAuthorization
{
    public const string BrowserEditorPolicy = "BrowserCatalogEditor";
    public const string ApiEditorPolicy = "ApiCatalogEditor";
    public const string EditorRole = "Catalog.Editor";
    public const string WriteScope = "Catalog.Write";
}
