using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;

namespace MathKX.Profiles.Rules;

/// <summary>
/// <see cref="PasswordPolicy"/> as Identity's password validator, so <see cref="UserManager{TUser}"/> and every route
/// that sets a password apply the same rule with the same codes (research R1). It replaces Identity's own validator.
/// </summary>
public sealed class PasswordPolicyValidator : IPasswordValidator<Profile>
{
    public Task<IdentityResult> ValidateAsync(UserManager<Profile> manager, Profile user, string? password)
    {
        var broken = PasswordPolicy.Check(password);
        return Task.FromResult(broken is null
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = broken, Description = broken }));
    }
}
