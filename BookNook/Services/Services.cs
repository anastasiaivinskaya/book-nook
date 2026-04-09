using BookNook.Domain;
using BookNook.DTOs;
using BookNook.Repositories;
using System.Security.Cryptography;
using System.Text;

namespace BookNook.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken ct);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct);
}

public interface IResourceService
{
    Task<ResourceDto> CreateAsync(ResourceCreateDto dto, User currentUser, CancellationToken ct);
    Task<List<ResourceDto>> GetAllAsync(CancellationToken ct);
}

public interface IBookingService
{
    Task<List<BookingResponseDto>> CreateAsync(User currentUser, BookingRequestDto dto, CancellationToken ct);
    Task<BookingResponseDto> UpdateAsync(User currentUser, Guid bookingId, BookingUpdateDto dto, CancellationToken ct);
    Task CancelAsync(User currentUser, Guid bookingId, CancellationToken ct);
}

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;

    public AuthService(IUserRepository users) => _users = users;

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken ct)
    {
        var existing = await _users.GetByEmailAsync(dto.Email, ct);
        if (existing is not null)
        {
            throw new InvalidOperationException("User with this email already exists.");
        }

        var user = new User(
            dto.Name.Trim(),
            dto.Email.Trim().ToLowerInvariant(),
            Hash(dto.Password),
            dto.Role,
            dto.IsLibraryCardVerified);
        var token = Guid.NewGuid().ToString("N");
        user.SetAuthToken(token);

        await _users.AddAsync(user, ct);
        await _users.SaveChangesAsync(ct);

        return new AuthResponseDto { UserId = user.Id, Token = token };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct)
    {
        var user = await _users.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant(), ct)
            ?? throw new InvalidOperationException("Invalid credentials.");

        if (user.PasswordHash != Hash(dto.Password))
        {
            throw new InvalidOperationException("Invalid credentials.");
        }

        var token = Guid.NewGuid().ToString("N");
        user.SetAuthToken(token);
        await _users.SaveChangesAsync(ct);

        return new AuthResponseDto { UserId = user.Id, Token = token };
    }

    private static string Hash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}

public sealed class ResourceService : IResourceService
{
    private readonly IResourceRepository _resources;
    public ResourceService(IResourceRepository resources) => _resources = resources;

    public async Task<ResourceDto> CreateAsync(ResourceCreateDto dto, User currentUser, CancellationToken ct)
    {
        if (currentUser.Role != UserRole.Admin)
        {
            throw new UnauthorizedAccessException("Only admin can create resources.");
        }

        Resource resource = dto.Type switch
        {
            ResourceType.ReadingTable => new ReadingTableResource(dto.Name.Trim()),
            ResourceType.RareBook => new RareBookResource(dto.Name.Trim()),
            ResourceType.ClubRoom => new ClubRoomResource(dto.Name.Trim()),
            _ => throw new InvalidOperationException("Unsupported resource type.")
        };

        await _resources.AddAsync(resource, ct);
        return ToDto(resource);
    }

    public async Task<List<ResourceDto>> GetAllAsync(CancellationToken ct)
    {
        var resources = await _resources.GetAllAsync(ct);
        return resources.Select(ToDto).ToList();
    }

    private static ResourceDto ToDto(Resource r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        Type = r.Type,
        MaxDurationHours = r.MaxDurationHours,
        RequiresLibraryCard = r.RequiresLibraryCard
    };
}

public sealed class BookingService : IBookingService
{
    private readonly IResourceRepository _resources;
    private readonly IBookingRepository _bookings;

    public BookingService(IResourceRepository resources, IBookingRepository bookings)
    {
        _resources = resources;
        _bookings = bookings;
    }

    public async Task<List<BookingResponseDto>> CreateAsync(User currentUser, BookingRequestDto dto, CancellationToken ct)
    {
        var resource = await _resources.GetByIdAsync(dto.ResourceId, ct)
            ?? throw new InvalidOperationException("Resource not found.");

        var userBookings = await _bookings.GetAllForUserAsync(currentUser.Id, ct);
        var resourceBookings = await _bookings.GetAllForResourceAsync(dto.ResourceId, ct);

        var instances = new List<(DateTime start, DateTime end)>();
        instances.Add((dto.StartUtc, dto.EndUtc));
        for (var i = 1; i <= dto.RecurringWeeks; i++)
        {
            instances.Add((dto.StartUtc.AddDays(7 * i), dto.EndUtc.AddDays(7 * i)));
        }

        var created = new List<Booking>();
        foreach (var instance in instances)
        {
            ValidateCommonRules(currentUser, resource, userBookings, resourceBookings, instance.start, instance.end, dto.Purpose);
            var booking = new Booking(
                currentUser.Id,
                resource.Id,
                instance.start,
                instance.end,
                dto.Purpose,
                dto.RecurringWeeks > 0);
            created.Add(booking);
        }

        await _bookings.AddRangeAsync(created, ct);
        await _bookings.SaveChangesAsync(ct);

        return created.Select(ToDto).ToList();
    }

    public async Task<BookingResponseDto> UpdateAsync(User currentUser, Guid bookingId, BookingUpdateDto dto, CancellationToken ct)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, ct)
            ?? throw new InvalidOperationException("Booking not found.");

        if (booking.UserId != currentUser.Id && currentUser.Role != UserRole.Admin)
        {
            throw new UnauthorizedAccessException("You can edit only your bookings.");
        }

        var userBookings = (await _bookings.GetAllForUserAsync(booking.UserId, ct))
            .Where(x => x.Id != booking.Id)
            .ToList();
        var resourceBookings = (await _bookings.GetAllForResourceAsync(booking.ResourceId, ct))
            .Where(x => x.Id != booking.Id)
            .ToList();

        ValidateCommonRules(currentUser, booking.Resource, userBookings, resourceBookings, dto.StartUtc, dto.EndUtc, dto.Purpose);

        booking.Reschedule(dto.StartUtc, dto.EndUtc, dto.Purpose);
        await _bookings.SaveChangesAsync(ct);
        return ToDto(booking);
    }

    public async Task CancelAsync(User currentUser, Guid bookingId, CancellationToken ct)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, ct)
            ?? throw new InvalidOperationException("Booking not found.");

        if (booking.UserId != currentUser.Id && currentUser.Role != UserRole.Admin)
        {
            throw new UnauthorizedAccessException("You can cancel only your bookings.");
        }

        booking.Cancel();
        await _bookings.SaveChangesAsync(ct);
    }

    private static void ValidateCommonRules(
        User user,
        Resource resource,
        IEnumerable<Booking> userBookings,
        IEnumerable<Booking> resourceBookings,
        DateTime startUtc,
        DateTime endUtc,
        string? purpose)
    {
        resource.ValidateBooking(user, startUtc, endUtc, purpose);

        var userDayCount = userBookings.Count(x => x.StartUtc.Date == startUtc.Date);
        if (userDayCount >= 2)
        {
            throw new InvalidOperationException("Daily limit reached: no more than 2 bookings.");
        }

        if (resource.Type == ResourceType.RareBook)
        {
            var weekStart = startUtc.Date.AddDays(-(int)startUtc.DayOfWeek);
            var weekEnd = weekStart.AddDays(7);
            var rareBooksInWeek = userBookings.Count(x =>
                x.Resource.Type == ResourceType.RareBook &&
                x.StartUtc >= weekStart &&
                x.StartUtc < weekEnd);
            if (rareBooksInWeek >= 1)
            {
                throw new InvalidOperationException("Only one rare book booking per week is allowed.");
            }
        }

        var resourceOverlaps = resourceBookings.Any(x => IsOverlap(x.StartUtc, x.EndUtc, startUtc, endUtc));
        if (resourceOverlaps)
        {
            throw new InvalidOperationException("Resource already booked for this time range.");
        }

        var userOverlap = userBookings.Any(x =>
            x.Resource.Type == ResourceType.ReadingTable &&
            resource.Type == ResourceType.ReadingTable &&
            IsOverlap(x.StartUtc, x.EndUtc, startUtc, endUtc));
        if (userOverlap)
        {
            throw new InvalidOperationException("User cannot have two table bookings at the same time.");
        }
    }

    private static bool IsOverlap(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd) =>
        aStart < bEnd && bStart < aEnd;

    private static BookingResponseDto ToDto(Booking b) => new()
    {
        Id = b.Id,
        UserId = b.UserId,
        ResourceId = b.ResourceId,
        StartUtc = b.StartUtc,
        EndUtc = b.EndUtc,
        IsRecurring = b.IsRecurring,
        Purpose = b.Purpose,
        Status = b.Status
    };
}
