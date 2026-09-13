using StepWise.Auth;
using StepWise.Files;
using StepWise.Organizations;
using StepWise.Workspaces;
using StepWise.Admin;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

using Asp.Versioning;
using FluentValidation;
using Json.Schema;
using Npgsql;
using ProtoBuf.Grpc.Server;
using Quartz;
using Swashbuckle.AspNetCore.SwaggerGen;

using StepWise.AspNetCore.Extensions;
using StepWise.Configuration.Options;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Extensibility;
using StepWise.FluentValidation;
using StepWise.Documents;
using StepWise.Runbooks;
using StepWise.Jobs;
using StepWise.OpenApi;
using StepWise.Orchestration;
using StepWise.Server;
using StepWise.Server.Data.Extensions;
using StepWise.Services.Mail;
using Microsoft.AspNetCore.HttpOverrides;
using StepWise.Secrets;

#if (DEBUG)
var IsDebugBuild = true;
#else
    var IsDebugBuild = false;
#endif

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
// builder.Host.UseSerilog();

// Set our envar configuration prefix to STEPWISE_
builder.Configuration.AddEnvironmentVariables(prefix: "SW_");
var config = builder.Configuration.Get<StepWiseOptions>();

// Add services to the container.
builder.Services.Configure<StepWiseOptions>(builder.Configuration);
builder.Services.Configure<MailOptions>(builder.Configuration.GetSection("Mail"));
builder.Services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
builder.Services.AddCodeFirstGrpc();
builder.Services.AddStepWiseAdmin();


// Add StepWise services
builder.Services.AddStepWiseRunner();
builder.Services.AddStepWisePlugins();
builder.Services.AddStepWiseFiles();
builder.Services.AddStepWiseOrganizations();
builder.Services.AddStepWiseWorkspaces();
builder.Services.AddStepWiseJobs();
builder.Services.AddStepWiseDocuments();
builder.Services.AddStepWiseRunbooks();
builder.Services.AddStepWiseSecrets();

builder.Services.AddTransient<IMailService, MailKitMailService>();
builder.Services.AddScoped<HttpContextLinkGenerator>();

// Add validators
ValidatorOptions.Global.PropertyNameResolver = CamelCasePropertyNameResolver.ResolvePropertyName;

builder.Services.AddControllers(options => {
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
}).AddJsonOptions(options => {
    var enumConverter = new JsonStringEnumConverter();
    options.JsonSerializerOptions.Converters.Add(enumConverter);
});
builder.Services.AddApiVersioning(opts => {
    opts.DefaultApiVersion = new ApiVersion(1);
    opts.AssumeDefaultVersionWhenUnspecified = true;
}).AddMvc().AddApiExplorer();
builder.Services.AddSignalR();


var dataOptions = new StepWiseDataOptions();
builder.Configuration.GetSection("Data").Bind(dataOptions);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var connStringBuilder = new NpgsqlConnectionStringBuilder(connectionString);
if (dataOptions.DbHost is not null) connStringBuilder.Host = dataOptions.DbHost;
if (dataOptions.DbUsername is not null) connStringBuilder.Username = dataOptions.DbUsername;
if (dataOptions.DbPassword is not null) connStringBuilder.Password = dataOptions.DbPassword;

builder.Services.AddDbContextPool<StepWiseDbContext>(options =>
    options
    .AddInterceptors(new SelectForUpdateCommandInterceptor())
    .UseNpgsql(connStringBuilder.ToString(), options =>
        options
            .MapStepWiseEnums()
            .MigrationsHistoryTable("__ef_migrations_history"))
    // .UseModel(StepWiseDbContextModel.Instance)
    );
if (builder.Environment.EnvironmentName == "Development") {
    LinqToDB.Data.DataConnection.TurnTraceSwitchOn();
    LinqToDB.Data.DataConnection.WriteTraceLine = (message, displayName, level) => { Console.WriteLine($"{message} {displayName}"); };
}

// Configure Data Protection to use EF Core storage
var dp = builder.Services.AddDataProtection().SetApplicationName("stepwise");
if (config?.DataProtection.AwsSsm is not null) {
    dp.PersistKeysToAWSSystemsManager(config?.DataProtection.AwsSsm.ParameterNamePrefix);
} else {
    dp.PersistKeysToDbContext<StepWiseDbContext>();
}


// builder.Services.AddDatabaseDeveloperPageExceptionFilter();
// Add Quartz
// builder.Services.AddQuartz(q => {
//     q.UseMicrosoftDependencyInjectionJobFactory();
//     q.UsePersistentStore(options => {
//         options.UseJsonSerializer();
//         options.UsePostgres(connStringBuilder.ToString());
//     });

//     var jobKey = new JobKey("SendEmailJob");
//     q.AddJob<Test>(opts => {
//         opts.WithIdentity(jobKey).StoreDurably();
//     });

//     q.AddTrigger(opts => opts
//         .ForJob(jobKey)
//         .WithIdentity("SendEmailJob-trigger"));
//          //This Cron interval can be described as "run every minute" (when second is zero)
// });

// builder.Services.AddQuartzServer(options => {
//     options.WaitForJobsToComplete = true;
// });

builder.Services.AddStepWiseAuth(builder.Configuration);
builder.Services.AddStepWiseOrchestration();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "Any", policy  => {
        policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddSwaggerGen(o => {
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "StepWise API", Version = "v1"});
    o.DocumentFilter<GlobalParameterDocumentFilter>();
    o.OperationFilter<SwaggerDefaultValues>();
    o.OperationFilter<BinaryPayloadFilter>();
    o.DocumentFilter<OrgIdDocumentFilter>();
    o.OperationFilter<OrgIdOperationFilter>();
    o.MapType<JsonSchema>(() => new OpenApiSchema { Type = "object" });
    o.EnableAnnotations();
});

var app = builder.Build();

app.UseStaticFiles();

app.UseAdmin();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || IsDebugBuild) {
    app.UseDeveloperExceptionPage();
    app.UseForwardedHeaders();
    app.UseMigrationsEndPoint();
    // app.UseHttpLogging();

    app.UseSwagger();
    app.UseSwaggerUI(
    options =>
    {
        var descriptions = app.DescribeApiVersions();

        // build a swagger endpoint for each discovered API version
        foreach ( var description in descriptions )
        {
            var url = $"/swagger/{description.GroupName}/swagger.json";
            var name = description.GroupName.ToUpperInvariant();
            options.SwaggerEndpoint( url, name );
        }
    } );
} else {
    app.UseForwardedHeaders();
}

using (var serviceScope = app.Services.CreateScope()) {
    var services = serviceScope.ServiceProvider;

    var pluginLoader = services.GetRequiredService<IPluginLoader>();
    await pluginLoader.LoadPluginsAsync();

    var dbContext = services.GetRequiredService<StepWiseDbContext>();
    // var config = services.GetRequiredService<IOptions<StepWiseOptions>>().Value;

    if (config!.Data.AutoMigrate) {
        var migrations = dbContext.Database.GetPendingMigrations().ToList();
        if (migrations.Count > 0) {
            Console.WriteLine("Migrating DB");
            await dbContext.Database.MigrateAsync();
            var conn = (NpgsqlConnection)dbContext.Database.GetDbConnection();
            if (conn.State is System.Data.ConnectionState.Closed) conn.Open();
            // Reload types so extensions, enums, and other new types are detected
            conn.ReloadTypes();
        }
        await Initializer.FirstRun(dbContext);
    }

    Console.WriteLine("Warming DB");
    dbContext.Database.OpenConnection();
    dbContext.Database.CloseConnection();

    // app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    // app.UseHsts();
}

// TODO: Move this into the hosted background service?
if (!app.Environment.IsEnvironment("Test"))
{
    var monitorLoop = app.Services.GetRequiredService<MonitorLoop>();
    monitorLoop.StartMonitorLoop();
}

// app.UseHttpsRedirection();

app.UseRouting();
app.UseOrganizationContext();
app.UseCors("Any");
app.UseAuthentication();
// app.Use(async (ctx, next) => {
//     if (ctx.Request.Cookies["AUTH_ANON"] == null) {
//         var claims = new List<Claim> {
//             new Claim(System.Security.Claims.ClaimTypes.Anonymous, "true"),
//             new Claim(System.Security.Claims.ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
//         };
//         var identity = new ClaimsIdentity(claims, "StepWise.Anonymous");
//         await ctx.SignInAsync("StepWise.Anonymous", new ClaimsPrincipal(identity));
//     } else {
//         Console.WriteLine("Authenticating");
//         var authRes = await ctx.AuthenticateAsync("StepWise.Anonymous");
//         Console.WriteLine(authRes.Dump());
//         if (authRes.Succeeded) ctx.User = authRes.Principal;
//     }
//     Console.WriteLine(ctx.User.Identity?.Dump());
//     await next.Invoke();
// });
app.UseAuthorization();

app.MapControllers();
// app.MapGrpcService<WorkflowService>();
app.MapDocuments();
app.MapDefaultEndpoints();


app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
