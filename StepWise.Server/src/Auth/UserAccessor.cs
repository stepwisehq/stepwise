using System.Security.Claims;


namespace StepWise.Server;

public interface IUserAccessor {
    ClaimsPrincipal User { get; }
}

public class UserAccessor(
    IHttpContextAccessor http
) : IUserAccessor {
    private ClaimsPrincipal? _user;

    public ClaimsPrincipal User => 
        _user ?? http.HttpContext?.User ?? new();

    public void SetUser(ClaimsPrincipal user) => _user = user;
}