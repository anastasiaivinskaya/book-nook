using BookNook.Repositories;

namespace BookNook.Middleware;

public sealed class AuthTokenMiddleware
{
    private readonly RequestDelegate _next;

    public AuthTokenMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IUserRepository users)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = header["Bearer ".Length..].Trim();
            if (!string.IsNullOrWhiteSpace(token))
            {
                var user = await users.GetByTokenAsync(token, context.RequestAborted);
                if (user is not null)
                {
                    context.Items["CurrentUser"] = user;
                }
            }
        }

        await _next(context);
    }
}
