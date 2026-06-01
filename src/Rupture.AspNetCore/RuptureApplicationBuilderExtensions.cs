using Microsoft.AspNetCore.Builder;

namespace Rupture.AspNetCore;

public static class RuptureApplicationBuilderExtensions
{
    public static IApplicationBuilder UseRupture(this IApplicationBuilder app) =>
        app.UseMiddleware<RuptureMiddleware>();
}
