using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Security;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

/// <summary>Creates actor profiles from the browser cast editor.</summary>
[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = CatalogAuthorization.BrowserEditorPolicy)]
[Route("movies/cast/actors")]
public sealed class CastActorsController(IActorService actors, IAntiforgery antiforgery) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateActor([FromForm] ActorCreateDto request, CancellationToken cancellationToken)
    {
        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
        }

        var actor = await actors.CreateAsync(request, cancellationToken);
        return Content(actor.Id.ToString(CultureInfo.InvariantCulture), "text/plain");
    }
}
