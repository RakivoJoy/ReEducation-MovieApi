using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Repositories;

/// <summary>Reads and writes actor profiles.</summary>
public interface IActorRepository
{
    Task<List<ActorDto>> ListAsync(CancellationToken cancellationToken);
    Task<ActorDto?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Actor actor);
    Task<bool> UpdateAsync(int id, ActorUpdateDto request, CancellationToken cancellationToken);
}
