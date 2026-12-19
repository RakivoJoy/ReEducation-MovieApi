namespace MovieApi.Security;

/// <summary>
/// Defines the permission claim and policy names shared by the host and presentation layer.
/// </summary>
public static class CatalogAuthorization
{
    public const string BrowserEditorPolicy = "BrowserCatalogEditor";
    public const string ApiEditorPolicy = "ApiCatalogEditor";
    public const string PermissionClaim = "permission";
    public const string Write = "catalog.write";
    public const string DeleteMovie = "movies.delete";
    public const string CreateReview = "reviews.create";
    public const string DeleteReview = "reviews.delete";
}
