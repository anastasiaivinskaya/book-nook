namespace BookNook.Domain;

public enum UserRole
{
    Reader = 1,
    Admin = 2
}

public enum ResourceType
{
    ReadingTable = 1,
    RareBook = 2,
    ClubRoom = 3
}

public enum BookingStatus
{
    Active = 1,
    Cancelled = 2
}

public sealed class User
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsLibraryCardVerified { get; private set; }
    public string? AuthToken { get; private set; }

    public ICollection<Booking> Bookings { get; } = new List<Booking>();

    private User() { }

    public User(string name, string email, string passwordHash, UserRole role, bool isLibraryCardVerified)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        IsLibraryCardVerified = isLibraryCardVerified;
    }

    public void SetAuthToken(string token) => AuthToken = token;
}

public abstract class Resource
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public ResourceType Type { get; protected set; }
    public int MaxDurationHours { get; protected set; }
    public bool RequiresLibraryCard { get; protected set; }

    public ICollection<Booking> Bookings { get; } = new List<Booking>();

    protected Resource() { }

    protected Resource(string name, int maxDurationHours, bool requiresLibraryCard)
    {
        Name = name;
        MaxDurationHours = maxDurationHours;
        RequiresLibraryCard = requiresLibraryCard;
    }

    public virtual void ValidateBooking(User user, DateTime startUtc, DateTime endUtc, string? purpose)
    {
        if (endUtc <= startUtc)
        {
            throw new InvalidOperationException("End time must be greater than start time.");
        }

        var durationHours = (endUtc - startUtc).TotalHours;
        if (durationHours > MaxDurationHours)
        {
            throw new InvalidOperationException($"Maximum duration for resource is {MaxDurationHours} hours.");
        }

        if (RequiresLibraryCard && !user.IsLibraryCardVerified)
        {
            throw new InvalidOperationException("Verified library card is required for this resource.");
        }
    }
}

public sealed class ReadingTableResource : Resource
{
    private ReadingTableResource() { }

    public ReadingTableResource(string name) : base(name, 4, false)
    {
        Type = ResourceType.ReadingTable;
    }
}

public sealed class RareBookResource : Resource
{
    private RareBookResource() { }

    public RareBookResource(string name) : base(name, 2, true)
    {
        Type = ResourceType.RareBook;
    }
}

public sealed class ClubRoomResource : Resource
{
    private ClubRoomResource() { }

    public ClubRoomResource(string name) : base(name, 4, false)
    {
        Type = ResourceType.ClubRoom;
    }

    public override void ValidateBooking(User user, DateTime startUtc, DateTime endUtc, string? purpose)
    {
        base.ValidateBooking(user, startUtc, endUtc, purpose);
        if (string.IsNullOrWhiteSpace(purpose))
        {
            throw new InvalidOperationException("Purpose is required for club room bookings.");
        }
    }
}

public sealed class Booking
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public Guid ResourceId { get; private set; }
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public string? Purpose { get; private set; }
    public bool IsRecurring { get; private set; }
    public BookingStatus Status { get; private set; } = BookingStatus.Active;

    public User User { get; private set; } = null!;
    public Resource Resource { get; private set; } = null!;

    private Booking() { }

    public Booking(Guid userId, Guid resourceId, DateTime startUtc, DateTime endUtc, string? purpose, bool isRecurring)
    {
        UserId = userId;
        ResourceId = resourceId;
        StartUtc = startUtc;
        EndUtc = endUtc;
        Purpose = purpose;
        IsRecurring = isRecurring;
    }

    public void Reschedule(DateTime startUtc, DateTime endUtc, string? purpose)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
        Purpose = purpose;
    }

    public void Cancel() => Status = BookingStatus.Cancelled;
}
