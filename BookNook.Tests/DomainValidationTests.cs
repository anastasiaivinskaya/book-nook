using BookNook.Domain;

namespace BookNook.Tests;

public sealed class DomainValidationTests
{
    [Fact]
    public void RareBook_Requires_VerifiedLibraryCard()
    {
        var user = new User("Reader", "reader@test.com", "HASH", UserRole.Reader, false);
        var resource = new RareBookResource("Rare #1");

        Assert.Throws<InvalidOperationException>(() =>
            resource.ValidateBooking(user, DateTime.UtcNow, DateTime.UtcNow.AddHours(1), null));
    }

    [Fact]
    public void ClubRoom_Requires_Purpose()
    {
        var user = new User("Reader", "reader@test.com", "HASH", UserRole.Reader, true);
        var resource = new ClubRoomResource("Club A");

        Assert.Throws<InvalidOperationException>(() =>
            resource.ValidateBooking(user, DateTime.UtcNow, DateTime.UtcNow.AddHours(1), " "));
    }
}
