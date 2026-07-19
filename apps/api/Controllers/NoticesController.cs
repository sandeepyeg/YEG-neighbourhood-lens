using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Contracts;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/notices")]
public class NoticesController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public NoticesController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpGet("active")]
    public async Task<IActionResult> Active()
    {
        var facilityNotices = await _db.FacilityNotices
            .Where(n => n.IsActive)
            .OrderByDescending(n => n.StartUtc)
            .Select(n => new FacilityNoticeDto(n.FacilityName, n.NoticeType, n.Title,
                n.StartUtc ?? DateTime.MinValue, n.EndUtc, n.IsActive))
            .ToListAsync();

        var meta = new ResponseMetadata(DateTime.UtcNow, new List<SourceInfoDto>
        {
            new("Facility Notifications", "f8c5-vjun", DateTime.MinValue, DateTime.MinValue)
        });

        return Ok(new ApiResponse<List<FacilityNoticeDto>>(facilityNotices, meta));
    }
}
