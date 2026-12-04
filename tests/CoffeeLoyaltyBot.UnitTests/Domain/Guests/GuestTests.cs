using CoffeeLoyaltyBot.Domain.Common;
using CoffeeLoyaltyBot.Domain.Guests;

namespace CoffeeLoyaltyBot.UnitTests.Domain.Guests;

public sealed class GuestTests
{
    private const long TelegramUserId = 123456789;
    private const string ConsentVersion = "2026-12-01";
    private const long CustomerId = 42;

    private static readonly DateTimeOffset _now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumber _phone = PhoneNumber.Parse("+79991234567");

    [Fact]
    public void StartRegistration_ValidInput_CreatesGuestAwaitingContactWithPersonalDataConsent()
    {
        var guest = Guest.StartRegistration(TelegramUserId, "Анна", ConsentVersion, _now);

        guest.Id.ShouldNotBe(Guid.Empty);
        guest.TelegramUserId.ShouldBe(TelegramUserId);
        guest.FirstName.ShouldBe("Анна");
        guest.Status.ShouldBe(GuestStatus.AwaitingContact);
        guest.CreatedAt.ShouldBe(_now);
        guest.Phone.ShouldBeNull();
        guest.QuickRestoCustomerId.ShouldBeNull();

        var consent = guest.Consents.ShouldHaveSingleItem();
        consent.Type.ShouldBe(ConsentType.PersonalData);
        consent.DocumentVersion.ShouldBe(ConsentVersion);
        consent.GrantedAt.ShouldBe(_now);
        consent.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void StartRegistration_FirstNameWithSpaces_TrimsFirstName()
    {
        var guest = Guest.StartRegistration(TelegramUserId, "  Анна  ", ConsentVersion, _now);

        guest.FirstName.ShouldBe("Анна");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StartRegistration_NonPositiveTelegramUserId_Throws(long telegramUserId)
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => Guest.StartRegistration(telegramUserId, "Анна", ConsentVersion, _now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void StartRegistration_BlankFirstName_Throws(string firstName)
    {
        Should.Throw<ArgumentException>(
            () => Guest.StartRegistration(TelegramUserId, firstName, ConsentVersion, _now));
    }

    [Fact]
    public void StartRegistration_TooLongFirstName_Throws()
    {
        var firstName = new string('a', Guest.FirstNameMaxLength + 1);

        Should.Throw<ArgumentException>(
            () => Guest.StartRegistration(TelegramUserId, firstName, ConsentVersion, _now));
    }

    [Fact]
    public void SubmitContact_AwaitingContact_SavesPhoneAndMovesToPendingLink()
    {
        var guest = NewGuest();

        guest.SubmitContact(_phone);

        guest.Phone.ShouldBe(_phone);
        guest.Status.ShouldBe(GuestStatus.PendingLink);
    }

    [Fact]
    public void SubmitContact_SamePhoneAgain_IsNoOp()
    {
        var guest = NewGuest();
        guest.SubmitContact(_phone);

        guest.SubmitContact(PhoneNumber.Parse("8 999 123-45-67"));

        guest.Phone.ShouldBe(_phone);
        guest.Status.ShouldBe(GuestStatus.PendingLink);
    }

    [Fact]
    public void SubmitContact_DifferentPhoneWhilePendingLink_Throws()
    {
        var guest = NewGuest();
        guest.SubmitContact(_phone);

        Should.Throw<InvalidOperationException>(
            () => guest.SubmitContact(PhoneNumber.Parse("+79997654321")));
    }

    [Fact]
    public void SubmitContact_ActiveGuest_Throws()
    {
        var guest = ActiveGuest();

        Should.Throw<InvalidOperationException>(
            () => guest.SubmitContact(PhoneNumber.Parse("+79997654321")));
    }

    [Fact]
    public void LinkToCustomer_PendingLink_ActivatesGuest()
    {
        var guest = NewGuest();
        guest.SubmitContact(_phone);

        guest.LinkToCustomer(CustomerId, GuestOrigin.Existing);

        guest.QuickRestoCustomerId.ShouldBe(CustomerId);
        guest.Origin.ShouldBe(GuestOrigin.Existing);
        guest.Status.ShouldBe(GuestStatus.Active);
    }

    [Fact]
    public void LinkToCustomer_AwaitingContact_Throws()
    {
        var guest = NewGuest();

        Should.Throw<InvalidOperationException>(
            () => guest.LinkToCustomer(CustomerId, GuestOrigin.CreatedByBot));
    }

    [Fact]
    public void LinkToCustomer_SameCustomerAgain_IsNoOp()
    {
        var guest = ActiveGuest();

        guest.LinkToCustomer(CustomerId, GuestOrigin.CreatedByBot);

        guest.QuickRestoCustomerId.ShouldBe(CustomerId);
        guest.Status.ShouldBe(GuestStatus.Active);
    }

    [Fact]
    public void LinkToCustomer_DifferentCustomerWhenActive_Throws()
    {
        var guest = ActiveGuest();

        Should.Throw<InvalidOperationException>(
            () => guest.LinkToCustomer(CustomerId + 1, GuestOrigin.CreatedByBot));
    }

    [Fact]
    public void GrantMarketingConsent_NotGranted_AddsActiveConsent()
    {
        var guest = NewGuest();

        guest.GrantMarketingConsent(ConsentVersion, _now);

        guest.HasActiveConsent(ConsentType.Marketing).ShouldBeTrue();
        guest.Consents.Count.ShouldBe(2);
    }

    [Fact]
    public void GrantMarketingConsent_AlreadyGranted_IsNoOp()
    {
        var guest = NewGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);

        guest.GrantMarketingConsent(ConsentVersion, _now.AddMinutes(1));

        guest.Consents.Count(c => c.Type == ConsentType.Marketing).ShouldBe(1);
    }

    [Fact]
    public void RevokeMarketingConsent_Granted_SetsRevokedAtAndKeepsRecord()
    {
        var guest = NewGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);
        var revokedAt = _now.AddDays(1);

        guest.RevokeMarketingConsent(revokedAt);

        var marketing = guest.Consents.Single(c => c.Type == ConsentType.Marketing);
        marketing.RevokedAt.ShouldBe(revokedAt);
        guest.HasActiveConsent(ConsentType.Marketing).ShouldBeFalse();
        guest.HasActiveConsent(ConsentType.PersonalData).ShouldBeTrue();
    }

    [Fact]
    public void RevokeMarketingConsent_NotGranted_IsNoOp()
    {
        var guest = NewGuest();

        guest.RevokeMarketingConsent(_now);

        guest.Consents.ShouldHaveSingleItem().IsActive.ShouldBeTrue();
    }

    [Fact]
    public void GrantMarketingConsent_AfterRevoke_AddsNewRecord()
    {
        var guest = NewGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);
        guest.RevokeMarketingConsent(_now.AddDays(1));

        guest.GrantMarketingConsent(ConsentVersion, _now.AddDays(2));

        guest.Consents.Count(c => c.Type == ConsentType.Marketing).ShouldBe(2);
        guest.HasActiveConsent(ConsentType.Marketing).ShouldBeTrue();
    }

    [Fact]
    public void MarkBotBlocked_Twice_KeepsFirstDate()
    {
        var guest = ActiveGuest();

        guest.MarkBotBlocked(_now);
        guest.MarkBotBlocked(_now.AddHours(1));

        guest.BotBlockedAt.ShouldBe(_now);
    }

    [Fact]
    public void CanReceiveMarketing_ActiveWithMarketingConsent_IsTrue()
    {
        var guest = ActiveGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);

        guest.CanReceiveMarketing().ShouldBeTrue();
    }

    [Fact]
    public void CanReceiveMarketing_NotActive_IsFalse()
    {
        var guest = NewGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);

        guest.CanReceiveMarketing().ShouldBeFalse();
    }

    [Fact]
    public void CanReceiveMarketing_WithoutMarketingConsent_IsFalse()
    {
        var guest = ActiveGuest();

        guest.CanReceiveMarketing().ShouldBeFalse();
    }

    [Fact]
    public void CanReceiveMarketing_RevokedConsent_IsFalse()
    {
        var guest = ActiveGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);
        guest.RevokeMarketingConsent(_now.AddDays(1));

        guest.CanReceiveMarketing().ShouldBeFalse();
    }

    [Fact]
    public void CanReceiveMarketing_BotBlocked_IsFalseUntilUnblocked()
    {
        var guest = ActiveGuest();
        guest.GrantMarketingConsent(ConsentVersion, _now);

        guest.MarkBotBlocked(_now);
        guest.CanReceiveMarketing().ShouldBeFalse();

        guest.MarkBotUnblocked();
        guest.CanReceiveMarketing().ShouldBeTrue();
    }

    private static Guest NewGuest() =>
        Guest.StartRegistration(TelegramUserId, "Анна", ConsentVersion, _now);

    private static Guest ActiveGuest()
    {
        var guest = NewGuest();
        guest.SubmitContact(_phone);
        guest.LinkToCustomer(CustomerId, GuestOrigin.CreatedByBot);
        return guest;
    }
}
