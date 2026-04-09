using BookNook.Data;
using BookNook.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookNook.Repositories;

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken ct);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task<User?> GetByTokenAsync(string token, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IResourceRepository
{
    Task AddAsync(Resource resource, CancellationToken ct);
    Task<Resource?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<List<Resource>> GetAllAsync(CancellationToken ct);
}

public interface IBookingRepository
{
    Task AddRangeAsync(IEnumerable<Booking> bookings, CancellationToken ct);
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<List<Booking>> GetAllForResourceAsync(Guid resourceId, CancellationToken ct);
    Task<List<Booking>> GetAllForUserAsync(Guid userId, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(User user, CancellationToken ct) => await _db.Users.AddAsync(user, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) =>
        _db.Users.FirstOrDefaultAsync(x => x.Email == email, ct);

    public Task<User?> GetByTokenAsync(string token, CancellationToken ct) =>
        _db.Users.FirstOrDefaultAsync(x => x.AuthToken == token, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

public sealed class ResourceRepository : IResourceRepository
{
    private readonly AppDbContext _db;
    public ResourceRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(Resource resource, CancellationToken ct)
    {
        await _db.Resources.AddAsync(resource, ct);
        await _db.SaveChangesAsync(ct);
    }

    public Task<Resource?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Resources.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<Resource>> GetAllAsync(CancellationToken ct) =>
        _db.Resources.AsNoTracking().ToListAsync(ct);
}

public sealed class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;
    public BookingRepository(AppDbContext db) => _db = db;

    public async Task AddRangeAsync(IEnumerable<Booking> bookings, CancellationToken ct)
    {
        await _db.Bookings.AddRangeAsync(bookings, ct);
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Bookings.Include(x => x.Resource).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<Booking>> GetAllForResourceAsync(Guid resourceId, CancellationToken ct) =>
        _db.Bookings
            .Include(x => x.Resource)
            .Where(x => x.ResourceId == resourceId && x.Status == BookingStatus.Active)
            .ToListAsync(ct);

    public Task<List<Booking>> GetAllForUserAsync(Guid userId, CancellationToken ct) =>
        _db.Bookings
            .Include(x => x.Resource)
            .Where(x => x.UserId == userId && x.Status == BookingStatus.Active)
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
