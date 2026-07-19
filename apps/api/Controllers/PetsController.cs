using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Contracts;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/pets")]
public class PetsController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public PetsController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpGet("dog-breeds")]
    public async Task<IActionResult> DogBreeds()
    {
        var breeds = await _db.DogBreedSnapshots
            .OrderByDescending(b => b.LicensedCount)
            .Select(b => new DogBreedDto(b.BreedName, b.LicensedCount, b.SnapshotDate))
            .ToListAsync();

        var meta = new ResponseMetadata(DateTime.UtcNow, new List<SourceInfoDto>
        {
            new("Dog Breed Count", "b7xu-k2x2", DateTime.MinValue, DateTime.MinValue)
        });

        return Ok(new ApiResponse<List<DogBreedDto>>(breeds, meta));
    }
}
