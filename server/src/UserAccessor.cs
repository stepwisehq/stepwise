using System.Security.Claims;


namespace StepWise.Server;

public interface IUserAccesor {
    ClaimsPrincipal User { get; }
}

public class UserAccessor(
    IHttpContextAccessor http
) : IUserAccesor {
    public ClaimsPrincipal User => http.HttpContext!.User;
}