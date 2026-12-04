using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;

namespace MovieApi.Service.Contracts;

/// <summary>Provides actor profile operations.</summary>
public interface IActorService
{
    Task<List<ActorDto>> ListAsync(CancellationToken cancellationToken);
    Task<ActorDto?> FindAsync(int id, CancellationToken cancellationToken);
    Task<ActorDto> CreateAsync(ActorCreateDto request, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(int id, ActorUpdateDto request, CancellationToken cancellationToken);
}
