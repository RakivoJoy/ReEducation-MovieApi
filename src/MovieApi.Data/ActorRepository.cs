using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;

namespace MovieApi.Data;

/// <summary>Persists actor profiles through the scoped database context.</summary>
public sealed class ActorRepository(MovieDbContext context) : IActorRepository
{
    public Task<PagedResult<ActorDto>> ListAsync(PageRequest page, CancellationToken cancellationToken) =>
        Project(context.Actors.OrderBy(actor => actor.Id)).ToPageAsync(page, cancellationToken);

    public Task<ActorDto[]> ListForCastAsync(CancellationToken cancellationToken) =>
        Project(context.Actors.OrderBy(actor => actor.Name).ThenBy(actor => actor.Id)).ToArrayAsync(cancellationToken);

    public Task<int> CountMatchingAsync(int[] ids, CancellationToken cancellationToken) =>
        context.Actors.CountAsync(actor => ids.Contains(actor.Id), cancellationToken);

    public Task<ActorDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        Project(context.Actors.Where(actor => actor.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public void Add(Actor actor) => context.Actors.Add(actor);

    public async Task<bool> UpdateAsync(int id, ActorUpdateDto request, CancellationToken cancellationToken) =>
        await context.Actors.Where(actor => actor.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(actor => actor.Name, request.Name)
                .SetProperty(actor => actor.BirthYear, request.BirthYear), cancellationToken) > 0;

    private static IQueryable<ActorDto> Project(IQueryable<Actor> actors) =>
        actors.Select(actor => new ActorDto(actor.Id, actor.Name, actor.BirthYear));
}
