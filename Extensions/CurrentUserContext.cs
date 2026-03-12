using System.Security.Claims;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.API.Extensions;

/// <summary>
/// Implementation of ICurrentUserContext for accessing current user information from HTTP context
/// </summary>
public class CurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the CurrentUserContext class
    /// </summary>
    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>Gets the ID of the currently authenticated user</summary>
    public Guid? UserId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier);
            return claim != null && Guid.TryParse(claim.Value, out var userId) ? userId : null;
        }
    }

    /// <summary>Gets the email of the currently authenticated user</summary>
    public string? UserEmail => _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Email)?.Value;

    /// <summary>Gets the role of the currently authenticated user</summary>
    public UserRole? UserRole
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Role);
            return claim != null && Enum.TryParse<UserRole>(claim.Value, out var role) ? role : null;
        }
    }

    /// <summary>Gets a value indicating whether a user is authenticated</summary>
    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;
}
