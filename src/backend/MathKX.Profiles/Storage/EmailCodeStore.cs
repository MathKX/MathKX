using MathKX.Profiles.Rules;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Storage;

/// <summary>A typed code, judged; <see cref="Digest"/> names the stored code, to delete it only if it is still that one.</summary>
public sealed record JudgedEmailCode(EmailCodeCheck Check, byte[] Digest);

/// <summary>
/// The <c>email_codes</c> rows (specs/007 data-model.md; research R3), under the rule <see cref="EmailCode"/>. A try is
/// counted before the code is compared, so tries that overlap can never have more than three guesses between them.
/// </summary>
public sealed class EmailCodeStore(ProfilesDbContext db, TimeProvider time)
{
    /// <summary>
    /// Replaces the profile's code of this purpose with a new one and returns the code to send. Call it inside a transaction
    /// that has already changed the profile's row, so two replacements of one profile's code follow each other.
    /// </summary>
    public async Task<string> ReplaceAsync(Guid profileId, string purpose, CancellationToken cancellationToken)
    {
        var code = EmailCode.New(time.GetUtcNow());
        await DeleteAsync(profileId, purpose, cancellationToken);
        db.EmailCodes.Add(new EmailCodeRow
        {
            ProfileId = profileId,
            Purpose = purpose,
            Salt = code.Salt,
            Digest = code.Digest,
            ExpiresAt = code.ExpiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);
        return code.Code;
    }

    public Task<int> DeleteAsync(Guid profileId, string purpose, CancellationToken cancellationToken) =>
        db.EmailCodes.Where(c => c.ProfileId == profileId && c.Purpose == purpose).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteAllAsync(Guid profileId, CancellationToken cancellationToken) =>
        db.EmailCodes.Where(c => c.ProfileId == profileId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>Deletes the code only if it is still the one judged; <c>false</c> when another request changed it first.</summary>
    public async Task<bool> UseAsync(Guid profileId, string purpose, byte[] digest, CancellationToken cancellationToken) =>
        await db.EmailCodes.Where(c => c.ProfileId == profileId && c.Purpose == purpose && c.Digest == digest).ExecuteDeleteAsync(cancellationToken) > 0;

    /// <summary>
    /// Judges a typed code, or <c>null</c> when the profile has no code of this purpose. A wrong try is counted, and a
    /// spent code (expired, or at its third wrong try) deleted. A match is left for the caller to use with
    /// <see cref="UseAsync"/> in the transaction that acts on it.
    /// </summary>
    public async Task<JudgedEmailCode?> JudgeAsync(Guid profileId, string purpose, string? typed, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var row = await db.EmailCodes.AsNoTracking().SingleOrDefaultAsync(c => c.ProfileId == profileId && c.Purpose == purpose, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var stored = new StoredEmailCode(row.Salt, row.Digest, row.ExpiresAt, row.WrongTries);
        var counted = now < row.ExpiresAt && await ThisCode(profileId, purpose, row.Digest)
            .Where(c => c.WrongTries < EmailCode.MaxWrongTries)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.WrongTries, c => (short)(c.WrongTries + 1)), cancellationToken) > 0;

        var check = counted ? EmailCode.Check(stored, typed, now) : EmailCodeCheck.Spent;
        if (check != EmailCodeCheck.Match)
        {
            // Spent now, or by the tries that overlapped this one.
            await ThisCode(profileId, purpose, row.Digest)
                .Where(c => check == EmailCodeCheck.Spent || c.WrongTries >= EmailCode.MaxWrongTries)
                .ExecuteDeleteAsync(cancellationToken);
        }

        return new JudgedEmailCode(check, row.Digest);
    }

    private IQueryable<EmailCodeRow> ThisCode(Guid profileId, string purpose, byte[] digest) =>
        db.EmailCodes.Where(c => c.ProfileId == profileId && c.Purpose == purpose && c.Digest == digest);
}
