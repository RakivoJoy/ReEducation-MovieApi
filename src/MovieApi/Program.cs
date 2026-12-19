using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using MovieApi.Client;
using MovieApi.Components;
using MovieApi.Data;
using MovieApi.Extensions;
using MovieApi.Repositories;
using MovieApi.Security;
using MovieApi.Service.Contracts;
using MovieApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var cookieScheme = IdentityConstants.ApplicationScheme;
var authentication = builder.Services.AddAuthentication(cookieScheme);
authentication.AddCookie(cookieScheme, options =>
{
    options.Cookie.Name = "__Host-MovieApiIdentity";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Path = "/";
    options.LoginPath = "/account/login";
    options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/movies/cast/actors"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return context.Request.Path.StartsWithSegments("/api")
            ? Task.CompletedTask
            : context.Response.WriteAsync("Permission denied.");
    };
});

builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

var authorization = builder.Services.AddAuthorizationBuilder();
foreach (var policyName in new[] { CatalogAuthorization.BrowserEditorPolicy, "BrowserDeleteMovie" })
{
    authorization.AddPolicy(policyName, policy =>
    {
        policy.AddAuthenticationSchemes(cookieScheme).RequireAuthenticatedUser();
        policy.RequireClaim(CatalogAuthorization.PermissionClaim, policyName == "BrowserDeleteMovie"
            ? CatalogAuthorization.DeleteMovie : CatalogAuthorization.Write);
    });
}

authorization.AddPermissions(cookieScheme);
authorization.AddPolicy(CatalogAuthorization.ApiEditorPolicy, policy => policy
    .AddAuthenticationSchemes(cookieScheme)
    .RequireAuthenticatedUser().RequireClaim(CatalogAuthorization.PermissionClaim, CatalogAuthorization.Write));

builder.Services.AddControllers(options => options.ReturnHttpNotAcceptable = true)
    .AddApplicationPart(typeof(MovieApi.Controllers.MoviesController).Assembly);
builder.Services.AddApiVersioning(options =>
{
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
    // The existing routes have no version segment and serve the original contract.
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
}).AddMvc()
  .AddApiExplorer(options =>
  {
      options.GroupNameFormat = "'v'VVV";
      options.SubstituteApiVersionInUrl = true;
  });
builder.Services.AddScoped<ICastAssignmentRepository, CastAssignmentRepository>();
builder.Services.AddScoped<IMovieService, MovieCatalog>();
builder.Services.AddScoped<IActorService, ActorService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IServiceManager, ServiceManager>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IActorRepository, ActorRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
var accounts = builder.Services.AddIdentityCore<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AccountDbContext>();
accounts.AddSignInManager();
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.AddScoped<AccountRoles>();
builder.Services.AddScoped<AccountProvisioner>();
builder.Services.AddDbContext<AccountDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    options.UseSqlServer(configuration.GetConnectionString("MovieApi"),
        sql => sql.MigrationsHistoryTable("__AccountMigrationsHistory"));
});
// Use the application's configured SQL Server database for each scoped context.
builder.Services.AddDbContext<MovieDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("MovieApi")
        ?? throw new InvalidOperationException("The MovieApi connection string is required.");
    options.UseSqlServer(connectionString);
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<CatalogOpenApi>();
});
builder.Services.AddOpenApi("v2", options =>
{
    options.ShouldInclude = description => description.GroupName == "v2";
    options.AddDocumentTransformer<CatalogOpenApi>();
});

var app = builder.Build();

if (app.Configuration["Provision"] is { } command)
{
    if (!app.Environment.IsDevelopment() || command is not ("teachers" or "admin"))
        throw new InvalidOperationException("Select teachers or admin in Development.");

    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<AccountDbContext>();
    if (database.Database.GetDbConnection().Database != "MovieApiAuthDemo")
        throw new InvalidOperationException("Provisioning requires the isolated MovieApiAuthDemo database.");

    var file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MovieApi", "Provisioning", command + ".json");
    await database.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<AccountProvisioner>().SeedAsync(file, command == "admin");
    return;
}

app.UseHttpsRedirection();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Movie API v1");
        options.SwaggerEndpoint("/openapi/v2.json", "Movie API v2");
    });
    app.MapGet("/", () => Results.Redirect("/swagger/index.html")).ExcludeFromDescription();
}

// Authentication and content-type rejection can finish before the PATCH controller runs.
app.UseWhen(context => HttpMethods.IsPatch(context.Request.Method) && context.Request.Path.StartsWithSegments("/api/movies"),
    patch => patch.UseStatusCodePages(status =>
        Results.Problem(statusCode: status.HttpContext.Response.StatusCode).ExecuteAsync(status.HttpContext)));

app.UseAuthentication();
app.UseAuthorization();
// Razor component endpoints use antiforgery middleware to validate browser form submissions.
app.UseAntiforgery();

app.MapGet("/api/me", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var user = context.User;
    return new CurrentAccount(user.Identity!.Name!,
        user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).Distinct().Order().ToArray(),
        user.FindAll(CatalogAuthorization.PermissionClaim).Select(claim => claim.Value).Distinct().Order().ToArray());
}).RequireAuthorization()
    .WithSummary("Read the signed-in account's roles and permissions.")
    .Produces(401);

// The browser supplies the HttpOnly cookie. The caller must echo the separate request token.
app.MapGet("/api/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
    Results.Text(antiforgery.GetAndStoreTokens(context).RequestToken!))
    .RequireAuthorization()
    .WithSummary("Get the X-CSRF-TOKEN value for this signed-in session.")
    .Produces<string>(200, "text/plain")
    .Produces(401);

// Run after authorization so anonymous and forbidden callers retain their 401 and 403 responses.
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"),
    api => api.Use(async (context, next) =>
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(context))
        {
            await Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                detail: "Supply a valid X-CSRF-TOKEN for this session.").ExecuteAsync(context);
            return;
        }

        await next(context);
    }));

var controllers = app.MapControllers();
controllers.RequireCatalogPermissions();
app.MapLocalSignIn();

// Sign-out changes session state, so it requires a POST with a valid antiforgery token.
app.MapPost("/account/sign-out", async (HttpContext context, IAntiforgery antiforgery) =>
{
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    return Results.SignOut(new AuthenticationProperties { RedirectUri = "/movies" }, [cookieScheme]);
}).RequireAuthorization().ExcludeFromDescription();
// Discover the component routes in this assembly and render App as their shared HTML document.
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(CastEditor).Assembly);

// Complete optional development seeding before the application accepts requests.
app.SeedData();
app.Run();

/// <summary>Identifies the executable host for integration tests.</summary>
public partial class Program { }
