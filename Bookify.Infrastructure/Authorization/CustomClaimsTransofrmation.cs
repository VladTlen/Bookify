using Bookify.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Bookify.Infrastructure.Authorization;

internal sealed class CustomClaimsTransofrmation : IClaimsTransformation
{
	private readonly IServiceProvider _serivceProvider;

	public CustomClaimsTransofrmation(IServiceProvider serviceProvider)
	{
		_serivceProvider = serviceProvider;
	}
	public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
	{
		if(principal.HasClaim(claim => claim.Type == ClaimTypes.Role) && 
			principal.HasClaim(claim => claim.Type == JwtRegisteredClaimNames.Sub))
		{
			return principal;
		}

		using var scope = _serivceProvider.CreateScope();

		var authorizaitonService = scope.ServiceProvider.GetRequiredService<AuthorizationService>();

		var identityId = principal.GetIdentityId();

		var userRoles = await authorizaitonService.GetRolesForUserAsync(identityId!);

		var claimsIdentity = new ClaimsIdentity();

		claimsIdentity.AddClaim(new Claim(JwtRegisteredClaimNames.Sub, userRoles.Id.ToString()));

		foreach(var role in userRoles.Roles)
		{
			claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, role.Name));
		}

		principal.AddIdentity(claimsIdentity);

		return principal;
	}
}
