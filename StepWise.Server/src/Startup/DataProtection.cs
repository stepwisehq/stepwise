using Microsoft.AspNetCore.DataProtection;
using DataProtectionOptions = StepWise.Configuration.Options.DataProtectionOptions;
using StepWise.Data.Models;

namespace StepWise.Startup;

public static class DataProtectionConfiguration {
    public static IServiceCollection AddStepWiseDataProtection(this IServiceCollection services, IConfiguration configuration) {
        var options = configuration.GetSection("DataProtection").Get<DataProtectionOptions>() ?? new();
        var dp = services.AddDataProtection().SetApplicationName("stepwise");
        if (options.AwsSsm is not null) {
            dp.PersistKeysToAWSSystemsManager(options.AwsSsm.ParameterNamePrefix);
        } else {
            dp.PersistKeysToDbContext<StepWiseDbContext>();
        }
        return services;
    }
}
