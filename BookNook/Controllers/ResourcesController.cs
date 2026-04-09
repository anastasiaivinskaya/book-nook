using BookNook.Domain;
using BookNook.DTOs;
using BookNook.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookNook.Controllers;

[ApiController]
[Route("api/resources")]
public sealed class ResourcesController : ControllerBase
{
    private readonly IResourceService _resources;
    public ResourcesController(IResourceService resources) => _resources = resources;

    [HttpGet]
    public async Task<ActionResult<List<ResourceDto>>> GetAll(CancellationToken ct)
    {
        var result = await _resources.GetAllAsync(ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ResourceDto>> Create([FromBody] ResourceCreateDto dto, CancellationToken ct)
    {
        var currentUser = RequireUser();
        var result = await _resources.CreateAsync(dto, currentUser, ct);
        return Ok(result);
    }

    private User RequireUser()
    {
        var user = HttpContext.Items["CurrentUser"] as User;
        if (user is null)
        {
            throw new UnauthorizedAccessException("Authorization required. Use Bearer token.");
        }

        return user;
    }
}
