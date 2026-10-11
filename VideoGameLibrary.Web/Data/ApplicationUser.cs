using Microsoft.AspNetCore.Identity;

namespace VideoGameLibrary.Web.Data;

/// <summary>
/// Custom user entity for the web application, extending ASP.NET Core Identity's default user class.
/// </summary>
/// <remarks>
/// Inheriting from <see cref="IdentityUser"/> gives this class standard user account fields
/// such as unique ID (<c>Id</c>), username (<c>UserName</c>), email, hashed password, and security stamps.
/// Additional custom profile fields can be added directly to this class as properties in the future.
/// </remarks>
public class ApplicationUser : IdentityUser
{
}
