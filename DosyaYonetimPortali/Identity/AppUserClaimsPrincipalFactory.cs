using System.Security.Claims;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DosyaYonetimPortali.Identity;

/// <summary>
/// ASP.NET Core Identity oturum çerezine standart taleplerin (Id, UserName, Email, Roller)
/// yanında kullanıcının tam adını da (FullName) ekler.
/// </summary>
public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, AppRole>
{
    public AppUserClaimsPrincipalFactory(
        UserManager<AppUser> userManager,
        RoleManager<AppRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaimTypes.FullName, user.FullName));
        return identity;
    }
}
