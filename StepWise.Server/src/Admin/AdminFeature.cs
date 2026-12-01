using MudBlazor.Services;
using AdminRoot = StepWise.Server.src.Admin.Admin;

namespace StepWise.Admin;

public static class AdminFeature {
    public static IServiceCollection AddStepWiseAdmin(this IServiceCollection services) {
        services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddMudServices();
        return services;
    }

    public static IApplicationBuilder UseAdmin(this IApplicationBuilder app) {
        app.Map("/admin", blazor => {
            blazor.UseRouting();
            blazor.UseStaticFiles();
            blazor.UseAntiforgery();
            blazor.UseAuthentication();
            blazor.UseAuthorization();
            blazor.UseBlazorFrameworkFiles("/admin");
            blazor.UseEndpoints(e => e.MapRazorComponents<AdminRoot>().AddInteractiveServerRenderMode());
        });
        return app;
    }
}
