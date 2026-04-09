using BookNook.Domain;
using BookNook.DTOs;
using BookNook.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookNook.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;
    public BookingsController(IBookingService bookings) => _bookings = bookings;

    [HttpPost]
    public async Task<ActionResult<List<BookingResponseDto>>> Create([FromBody] BookingRequestDto dto, CancellationToken ct)
    {
        var user = RequireUser();
        var result = await _bookings.CreateAsync(user, dto, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BookingResponseDto>> Update(Guid id, [FromBody] BookingUpdateDto dto, CancellationToken ct)
    {
        var user = RequireUser();
        var result = await _bookings.UpdateAsync(user, id, dto, ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var user = RequireUser();
        await _bookings.CancelAsync(user, id, ct);
        return NoContent();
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
