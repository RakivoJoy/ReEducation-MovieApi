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
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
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

var authMode = builder.Configuration["AuthMode"] ?? "Entra";
var practice = authMode == "Practice" && builder.Environment.IsDevelopment();
var localIdentity = authMode == "Identity" && builder.Environment.IsDevelopment();
var localPermissions = practice || localIdentity;
if (!localPermissions && authMode != "Entra")
{
    throw new InvalidOperationException("Unsupported authentication mode for this environment.");
}

var developmentSignIn = new DevelopmentEditorSignIn(!localPermissions && builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("DevelopmentAuth:Enabled"));
builder.Services.AddSingleton(developmentSignIn);

var entraWeb = builder.Configuration.GetSection("EntraWeb");
var webSignInConfigured = !localPermissions && !developmentSignIn.Enabled
    && Guid.TryParse(entraWeb["TenantId"], out var webTenantId)
    && webTenantId != Guid.Empty
    && Guid.TryParse(entraWeb["ClientId"], out var webClientId)
    && webClientId != Guid.Empty;
var cookieScheme = localIdentity ? IdentityConstants.ApplicationScheme : CookieAuthenticationDefaults.AuthenticationScheme;
var authentication = builder.Services.AddAuthentication(cookieScheme);
if (webSignInConfigured)
{
    // OIDC validates the identity at sign-in. A protected cookie carries the session on later requests.
    authentication.AddMicrosoftIdentityWebApp(entraWeb);
    builder.Services.Configure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.ResponseType = OpenIdConnectResponseType.Code;
        // PKCE ties the authorization code to the browser's original sign-in challenge.
        options.UsePkce = true;
        options.SaveTokens = false;
        options.RequireHttpsMetadata = true;
        // Keep Entra's claim names visible and tell ASP.NET Core which ones represent name and role.
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = "roles";
    });
}
else
{
    // The browser uses the cookie handler for public browsing and optional development sign-in.
    authentication.AddCookie(cookieScheme);
}

builder.Services.Configure<CookieAuthenticationOptions>(cookieScheme, options =>
{
    options.Cookie.Name = localIdentity ? "__Host-MovieApiIdentity" : "__Host-MovieApi";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Path = "/";
    options.LoginPath = localIdentity ? "/account/login" : "/account/sign-in";
    if (localIdentity)
        options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
    var validatePrincipal = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        // A cookie issued by a previous development run can still be present after a restart.
        if (!developmentSignIn.Enabled && context.Properties.Items.ContainsKey(DevelopmentEditorSignIn.TicketMarker))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        await validatePrincipal(context);
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        // A signed-in viewer can authenticate successfully and still lack editor access.
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return context.Response.WriteAsync(localIdentity ? "Permission denied." : "Editor access is required.");
    };
});

var entraApi = builder.Configuration.GetSection("EntraApi");
if (practice)
{
    var secret = builder.Configuration["Authentication:Schemes:Practice:SigningKeys:0:Value"]
        ?? throw new InvalidOperationException("Create a Practice signing key with dotnet user-jwts first.");
    authentication.AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events.OnTokenValidated = context =>
        {
            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            foreach (var scope in identity.FindAll("scope").ToArray())
                identity.AddClaim(new Claim("permission", scope.Value));
            return Task.CompletedTask;
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = "dotnet-user-jwts",
            ValidAudience = "movie-api",
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(secret)),
            ClockSkew = TimeSpan.Zero
        };
    });
}
else if (!localIdentity)
{
    authentication.AddJwtBearer(options =>
    {
        // The API trusts only v2 tokens for its own registration in the configured tenant.
        // Without both IDs there is no authority, audience, or signing key to accept a token.
        if (Guid.TryParse(entraApi["TenantId"], out var tenantId) && tenantId != Guid.Empty
            && Guid.TryParse(entraApi["ClientId"], out var clientId) && clientId != Guid.Empty)
        {
            options.Authority = $"https://login.microsoftonline.com/{tenantId:D}/v2.0";
            options.Audience = clientId.ToString("D");
        }

        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "roles";
    });
}

var authorization = builder.Services.AddAuthorizationBuilder();
foreach (var policyName in new[] { CatalogAuthorization.BrowserEditorPolicy, "BrowserDeleteMovie" })
{
    authorization.AddPolicy(policyName, policy =>
    {
        policy.AddAuthenticationSchemes(cookieScheme).RequireAuthenticatedUser();
        if (localIdentity)
            policy.RequireClaim("permission", policyName == "BrowserDeleteMovie"
                ? CatalogPermissions.DeleteMovie : CatalogPermissions.Write);
        else
            policy.RequireRole(CatalogAuthorization.EditorRole);
    });
}

if (localPermissions)
{
    var scheme = localIdentity
        ? OpenIddict.Validation.AspNetCore.OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme
        : JwtBearerDefaults.AuthenticationScheme;
    authorization.AddPermissions(scheme);
    authorization.AddPolicy(CatalogAuthorization.ApiEditorPolicy, policy => policy
        .AddAuthenticationSchemes(scheme)
        .RequireAuthenticatedUser().RequireClaim("permission", CatalogPermissions.Write));
}
else
{
    authorization.AddPolicy(CatalogAuthorization.ApiEditorPolicy, policy => policy
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .RequireRole(CatalogAuthorization.EditorRole)
        // Entra can send multiple delegated scopes in a single space-delimited claim.
        .RequireAssertion(context => context.User.FindAll("scp").Any(claim => claim.Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(CatalogAuthorization.WriteScope, StringComparer.Ordinal))));
}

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
if (localIdentity)
{
    accounts.AddSignInManager();
    builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
    builder.Logging.AddFilter("OpenIddict", LogLevel.Warning);
    builder.Services.AddLocalIssuer();
}
builder.Services.AddScoped<AccountRoles>();
builder.Services.AddScoped<AccountProvisioner>();
builder.Services.AddDbContext<AccountDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    options.UseSqlServer(configuration.GetConnectionString("MovieApi"),
        sql => sql.MigrationsHistoryTable("__AccountMigrationsHistory"));
    options.UseOpenIddict();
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
    if (localPermissions)
        options.AddDocumentTransformer<CatalogOpenApi>();
});
builder.Services.AddOpenApi("v2", options =>
{
    options.ShouldInclude = description => description.GroupName == "v2";
    if (localPermissions)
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
    if (localIdentity)
        await LocalIssuer.RegisterSwaggerAsync(scope.ServiceProvider);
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
        if (localIdentity)
        {
            options.OAuthClientId("swagger");
            options.OAuthUsePkce();
            options.OAuthScopes("movie-api");
        }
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

var controllers = app.MapControllers();
if (localPermissions)
    controllers.RequireCatalogPermissions();
// The return URL is fixed by the app so a sign-in request cannot redirect to an external site.
if (localIdentity)
{
    app.MapLocalSignIn();
    app.MapLocalIssuer();
}
else if (developmentSignIn.Enabled)
{
    // A cookie challenge sends an anonymous browser to the catalog, where it can submit the local sign-in form.
    app.MapGet("/account/sign-in", () => Results.Redirect("/movies")).ExcludeFromDescription();
    app.MapPost("/account/sign-in", async (HttpContext context, IAntiforgery antiforgery) =>
    {
        return await antiforgery.IsRequestValidAsync(context)
            ? DevelopmentEditorSignIn.CreateSignInResult()
            : Results.BadRequest();
    }).ExcludeFromDescription();
}
else
{
    app.MapGet("/account/sign-in", () => webSignInConfigured
        ? Results.Challenge(new AuthenticationProperties { RedirectUri = "/movies" },
            [OpenIdConnectDefaults.AuthenticationScheme])
        : Results.Text("Entra sign-in has not been configured.", statusCode: StatusCodes.Status503ServiceUnavailable))
        .ExcludeFromDescription();
}

// Sign-out changes session state, so it requires a POST with a valid antiforgery token.
app.MapPost("/account/sign-out", async (HttpContext context, IAntiforgery antiforgery) =>
{
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    // Clear the local cookie first, then end the remote session when Entra is configured.
    string[] schemes = webSignInConfigured
        ? [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]
        : [cookieScheme];
    return Results.SignOut(new AuthenticationProperties { RedirectUri = "/movies" }, schemes);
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
