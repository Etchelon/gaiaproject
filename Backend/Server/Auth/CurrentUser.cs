using System.Security.Claims;
using GaiaProject.Core.DataAccess.Abstractions;

namespace GaiaProject.Server.Auth;

/// <summary>
/// The signed-in user of the request: the id is the token's NameIdentifier claim (Supabase's sub), the username comes
/// from the profile and is null when the user has none. Nobody signed in: both null.
/// </summary>
public sealed class CurrentUser
{
	public string? Id { get; private set; }
	public string? Username { get; private set; }

	/// <summary>Middleware, after sign-in: fills the request's CurrentUser.</summary>
	public static async Task FromSignIn(HttpContext context, RequestDelegate next)
	{
		var id = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
		if (id != null)
		{
			var currentUser = context.RequestServices.GetRequiredService<CurrentUser>();
			var profile = await context.RequestServices.GetRequiredService<IProvideUserData>().GetUser(id);
			currentUser.Id = id;
			currentUser.Username = profile?.Username;
		}
		await next(context);
	}
}
