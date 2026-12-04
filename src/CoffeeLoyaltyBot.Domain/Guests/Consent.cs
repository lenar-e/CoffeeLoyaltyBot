namespace CoffeeLoyaltyBot.Domain.Guests;

/// <summary>
/// A consent given by a guest for a specific version of a legal document.
/// A revoked consent is kept with <see cref="RevokedAt"/> set: it is evidence that consent existed.
/// Consents are created and revoked only through <see cref="Guest"/>.
/// </summary>
public sealed class Consent
{
    // For EF Core: properties are populated from the database.
    private Consent()
    {
        DocumentVersion = null!;
    }

    internal Consent(ConsentType type, string documentVersion, DateTimeOffset grantedAt)
    {
        Id = Guid.CreateVersion7(grantedAt);
        Type = type;
        DocumentVersion = documentVersion;
        GrantedAt = grantedAt;
    }

    public Guid Id { get; private set; }

    public ConsentType Type { get; private set; }

    /// <summary>Version of the document text the guest agreed to.</summary>
    public string DocumentVersion { get; private set; }

    public DateTimeOffset GrantedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    internal void Revoke(DateTimeOffset now)
    {
        if (IsActive)
        {
            RevokedAt = now;
        }
    }
}
