using CoffeeLoyaltyBot.Domain.Common;
using CoffeeLoyaltyBot.Domain.Guests;
using CoffeeLoyaltyBot.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CoffeeLoyaltyBot.IntegrationTests.Data;

public sealed class GuestPersistenceTests(PostgresFixture database) : IAsyncLifetime
{
    private const string ConsentVersion = "2026-12-01";

    // PostgreSQL stores microseconds and Npgsql writes only UTC offsets, so whole UTC seconds round-trip exactly.
    private static readonly DateTimeOffset _now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await database.ResetAsync(_ct);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task SaveChanges_GuestWithAllFields_ReadsBackSameValues()
    {
        var guest = Guest.StartRegistration(111, "Анна", ConsentVersion, _now);
        guest.SubmitContact(PhoneNumber.Parse("+79991234567"));
        guest.LinkToCustomer(42, GuestOrigin.CreatedByBot);
        guest.GrantMarketingConsent(ConsentVersion, _now.AddMinutes(1));
        guest.RevokeMarketingConsent(_now.AddMinutes(2));
        guest.MarkBotBlocked(_now.AddMinutes(3));
        await SaveAsync(guest);

        await using var dbContext = database.CreateDbContext();
        var saved = await dbContext.Guests.Include(g => g.Consents).SingleAsync(g => g.Id == guest.Id, _ct);

        saved.TelegramUserId.ShouldBe(111);
        saved.FirstName.ShouldBe("Анна");
        saved.Phone.ShouldBe(PhoneNumber.Parse("+79991234567"));
        saved.QuickRestoCustomerId.ShouldBe(42);
        saved.Origin.ShouldBe(GuestOrigin.CreatedByBot);
        saved.Status.ShouldBe(GuestStatus.Active);
        saved.BotBlockedAt.ShouldBe(_now.AddMinutes(3));
        saved.CreatedAt.ShouldBe(_now);

        saved.Consents.Count.ShouldBe(2);
        var personalData = saved.Consents.Single(c => c.Type == ConsentType.PersonalData);
        personalData.DocumentVersion.ShouldBe(ConsentVersion);
        personalData.GrantedAt.ShouldBe(_now);
        personalData.RevokedAt.ShouldBeNull();
        var marketing = saved.Consents.Single(c => c.Type == ConsentType.Marketing);
        marketing.GrantedAt.ShouldBe(_now.AddMinutes(1));
        marketing.RevokedAt.ShouldBe(_now.AddMinutes(2));
    }

    [Fact]
    public async Task SaveChanges_DuplicateTelegramUserId_ThrowsUniqueViolation()
    {
        await SaveAsync(Guest.StartRegistration(111, "Анна", ConsentVersion, _now));

        var exception = await Should.ThrowAsync<DbUpdateException>(
            () => SaveAsync(Guest.StartRegistration(111, "Анна", ConsentVersion, _now)));

        ShouldBeUniqueViolation(exception, "ix_guests_telegram_user_id");
    }

    [Fact]
    public async Task SaveChanges_DuplicateQuickRestoCustomerId_ThrowsUniqueViolation()
    {
        await SaveAsync(CreateLinkedGuest(telegramUserId: 111, quickRestoCustomerId: 42));

        var exception = await Should.ThrowAsync<DbUpdateException>(
            () => SaveAsync(CreateLinkedGuest(telegramUserId: 222, quickRestoCustomerId: 42)));

        ShouldBeUniqueViolation(exception, "ix_guests_quick_resto_customer_id");
    }

    [Fact]
    public async Task SaveChanges_TwoGuestsWithoutQuickRestoCustomer_Succeeds()
    {
        await SaveAsync(Guest.StartRegistration(111, "Анна", ConsentVersion, _now));
        await SaveAsync(Guest.StartRegistration(222, "Борис", ConsentVersion, _now));

        await using var dbContext = database.CreateDbContext();
        (await dbContext.Guests.CountAsync(g => g.QuickRestoCustomerId == null, _ct)).ShouldBe(2);
    }

    [Fact]
    public async Task SaveChanges_RemovedGuest_DeletesConsents()
    {
        var guest = Guest.StartRegistration(111, "Анна", ConsentVersion, _now);
        guest.GrantMarketingConsent(ConsentVersion, _now);
        await SaveAsync(guest);

        await using (var dbContext = database.CreateDbContext())
        {
            // Without loading the consents: the database itself must delete them (ON DELETE CASCADE).
            await dbContext.Guests.Where(g => g.Id == guest.Id).ExecuteDeleteAsync(_ct);
        }

        await using var check = database.CreateDbContext();
        (await check.Set<Consent>().CountAsync(_ct)).ShouldBe(0);
    }

    private static Guest CreateLinkedGuest(long telegramUserId, long quickRestoCustomerId)
    {
        var guest = Guest.StartRegistration(telegramUserId, "Анна", ConsentVersion, _now);
        guest.SubmitContact(PhoneNumber.Parse("+79991234567"));
        guest.LinkToCustomer(quickRestoCustomerId, GuestOrigin.Existing);
        return guest;
    }

    private static void ShouldBeUniqueViolation(DbUpdateException exception, string indexName)
    {
        var postgresException = exception.InnerException.ShouldBeOfType<PostgresException>();
        postgresException.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        postgresException.ConstraintName.ShouldBe(indexName);
    }

    // Each save uses its own context, like separate requests in the application.
    private async Task SaveAsync(Guest guest)
    {
        await using var dbContext = database.CreateDbContext();
        dbContext.Guests.Add(guest);
        await dbContext.SaveChangesAsync(_ct);
    }
}
