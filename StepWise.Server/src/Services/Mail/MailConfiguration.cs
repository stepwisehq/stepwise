using StepWise.Configuration.Options;

namespace StepWise.Services.Mail;

public static class MailConfiguration {
    public static IServiceCollection AddStepWiseMail(this IServiceCollection services, IConfiguration configuration) {
        services.Configure<MailOptions>(configuration.GetSection("Mail"));
        services.AddTransient<IMailService, MailKitMailService>();
        return services;
    }
}
