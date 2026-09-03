using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.OpenApi.Models;

using Asp.Versioning;
using FluentValidation;
using Json.Schema;
using Npgsql;
using ProtoBuf.Grpc.Server;
using Quartz;
using Swashbuckle.AspNetCore.SwaggerGen;

using StepWise.AspNetCore.Extensions;
using StepWise.Authorization;
using StepWise.Configuration.Options;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Extensibility;
using StepWise.FluentValidation;
using StepWise.Hubs;
using StepWise.Jobs;
using StepWise.OpenApi;
using StepWise.Orchestration;
using StepWise.Prose;
using StepWise.Security;
using StepWise.Server;
using StepWise.Server.Grpc.Services;
using StepWise.Server.Security;
using StepWise.Services;
using StepWise.Services.Mail;
using StepWise.Services.Storage;
using Microsoft.AspNetCore.HttpOverrides;
using StepWise.Server.src.Admin;
using MudBlazor.Services;
using StepWise.Server.Auth;
using StepWise.Secrets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.IdentityModel.Tokens;

#if (DEBUG)
var IsDebugBuild = true;
#else
    var IsDebugBuild = false;
#endif

var builder = WebApplication.CreateBuilder(args);
// builder.Host.UseSerilog();

// Set our envar configuration prefix to STEPWISE_
builder.Configuration.AddEnvironmentVariables(prefix: "SW_");
var config = builder.Configuration.Get<StepWiseOptions>();

// Add services to the container.
builder.Services.Configure<StepWiseOptions>(builder.Configuration);
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection("Auth"));
builder.Services.Configure<MailOptions>(builder.Configuration.GetSection("Mail"));
builder.Services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
builder.Services.AddCodeFirstGrpc();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();


// Add StepWise services
builder.Services.AddRunner();
builder.Services.AddStepWisePlugins();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<JobService>();
builder.Services.AddScoped<PgBlobStorage>();
builder.Services.AddScoped<DocService>();
builder.Services.AddScoped<RunbookService>();
builder.Services.AddScoped<OrchestrationService>();
builder.Services.AddScoped<OrganizationService>();
builder.Services.AddScoped<SecretService>();

builder.Services.AddScoped<IUserAccessor>(x => x.GetRequiredService<UserAccessor>());
builder.Services.AddScoped<UserAccessor>();
builder.Services.AddScoped<IOrgAccessor>(x => x.GetRequiredService<OrgAccessor>());
builder.Services.AddScoped<OrgAccessor>();
builder.Services.AddTransient<IMailService, MailKitMailService>();
builder.Services.AddScoped<FileSystem>();
builder.Services.AddScoped<HttpContextLinkGenerator>();
builder.Services.AddScoped(s => s.GetRequiredService<IHttpContextAccessor>().HttpContext!.User);

// Add Prose
builder.Services.Configure<ProseOptions>(options => options.SchemaDir = "./lib/schemas");
builder.Services.AddSingleton<ProseMirror>();

// Add validators
ValidatorOptions.Global.PropertyNameResolver = CamelCasePropertyNameResolver.ResolvePropertyName;
builder.Services.AddScoped<IValidator<AuthRegisterDto>, AuthRegisterDtoValidator>();

builder.Services.AddControllers(options => {
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    var policy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(ctx => ctx.User.Identity?.AuthenticationType != "StepWise.Anonymous")
        .Build();
    options.Filters.Add(new AuthorizeFilter(policy));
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
var connStringBuilder = new NpgsqlConnectionStringBuilder(connectionString) {
    Host = dataOptions.DbHost,
    Username = dataOptions.DbUsername,
    Password = dataOptions.DbPassword
};

var dbDataSource = new NpgsqlDataSourceBuilder(connStringBuilder.ToString());
    dbDataSource
    .MapEnum<InputType>()
    .MapEnum<RunStatus>()
    .MapEnum<StepStatus>()
    .MapEnum<StepType>();


builder.Services.AddDbContextPool<StepWiseDbContext>(options =>
    options
    .AddInterceptors(new SelectForUpdateCommandInterceptor())
    .UseNpgsql(dbDataSource.Build(), options =>
        options
            .MigrationsHistoryTable("__ef_migrations_history")
            .MapEnum<InputType>()
            .MapEnum<RunStatus>()
            .MapEnum<StepStatus>()
            .MapEnum<StepType>())
    // .UseModel(StepWiseDbContextModel.Instance)
    .UseSnakeCaseNamingConvention());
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
Console.WriteLine(connStringBuilder.ToString());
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

builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options => {
        options.SignIn.RequireConfirmedAccount = true;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 0;
        options.ClaimsIdentity.UserIdClaimType = SWClaimTypes.Id;
        options.ClaimsIdentity.UserNameClaimType = SWClaimTypes.UserName;
        options.ClaimsIdentity.EmailClaimType = SWClaimTypes.Email;
        options.ClaimsIdentity.RoleClaimType = SWClaimTypes.Role;
    })
    .AddEntityFrameworkStores<StepWiseDbContext>()
    .AddDefaultTokenProviders()
    .AddSignInManager();
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, SwUserClaimsPrincipalFactory>();


var authBuilder = builder.Services.AddAuthentication()
    .AddJwtBearer()
    .AddCookie("StepWise.Anonymous", options => {
        options.Cookie.Name = "AUTH_ANON";
        options.Events.OnRedirectToAccessDenied = context => {
                context.Response.StatusCode = 403;
                return Task.CompletedTask;
        };
        options.Events.OnRedirectToLogin = context => {
                context.Response.StatusCode = 401;
                return Task.CompletedTask;
        };
    });

var googleAuth = config?.Auth.Google;
if (googleAuth is not null) {
    authBuilder.AddOAuth<GoogleOptions, StepWiseGoogleHandler>(GoogleDefaults.AuthenticationScheme, "Google", opts => {
        opts.ClientId = googleAuth.ClientId;
        opts.ClientSecret = googleAuth.ClientSecret;
        opts.CallbackPath = "/api/v1/auth/signin-google";
        opts.ClaimActions.MapAll();
    });
}

builder.Services.AddStepWiseAuthorization();
builder.Services.AddStepWiseOrchestration();

builder.Services.ConfigureApplicationCookie(options =>{
    // options.ExpireTimeSpan = TimeSpan.FromMinutes(1);
    // options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Name = "AUTH";
    options.ForwardDefaultSelector = ctx =>
        !StringValues.IsNullOrEmpty(ctx.Request.Headers.Authorization) ? "Bearer" : null;
        // ctx.Request.Cookies["AUTH_ANON"] != null ?
        // "StepWise.Anonymous" : null;
    options.Events.OnRedirectToAccessDenied = context => {
             context.Response.StatusCode = 403;
             return Task.CompletedTask;
    };

    options.Events.OnCheckSlidingExpiration = context => {
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToLogin = context => {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
    };

    options.Events.OnSignedIn = context => {
        var swAuth = JsonSerializer.Serialize(new {
            id = context.Principal?.Identity?.Name,
            org = int.Parse(context.Principal?.Claims?.FirstOrDefault(c => c.Type == "org")?.Value ?? "-1"),
            name = context.Principal?.Identity?.Name,
            email = context.Principal?.Identity?.Name,
            picture = context.Principal?.FindFirst(SWClaimTypes.Picture)?.Value,
            expiry = context.Properties.ExpiresUtc?.ToUnixTimeSeconds(),
            anonymous = context.Principal?.HasClaim(System.Security.Claims.ClaimTypes.Anonymous, "true") ?? false,
        });

        context.Response.AppendUnencodedCookie("AUTH_CLIENT", Convert.ToBase64String(Encoding.UTF8.GetBytes(swAuth)), new CookieOptions {
            Expires = context.Properties.ExpiresUtc,
            HttpOnly = false,
            SameSite = SameSiteMode.Strict,
        });
        return Task.CompletedTask;
    };
    options.Events.OnSigningOut = context => {
        context.Response.Cookies.Delete("AUTH_CLIENT");
        return Task.CompletedTask;
    };
});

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

app.Map("/admin", blazor => {
    blazor.UseRouting();
    blazor.UseStaticFiles();
    blazor.UseAntiforgery();
    blazor.UseAuthentication();
    blazor.UseAuthorization();
    blazor.UseBlazorFrameworkFiles("/admin");
    blazor.UseEndpoints(e => e.MapRazorComponents<Admin>().AddInteractiveServerRenderMode());
});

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
var monitorLoop = app.Services.GetRequiredService<MonitorLoop>();
monitorLoop.StartMonitorLoop();

// app.UseHttpsRedirection();

app.UseRouting();
app.Use(async (context, next) => {
    var org = context.RequestServices.GetRequiredService<OrgAccessor>();

    var orgIdStr = context.Request.Headers["x-sw-org-id"].ToString();
    if (!int.TryParse(orgIdStr, out var orgId)) orgId = -1;

    org.Id = orgId;

    await next.Invoke();
});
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
app.MapHub<DocHub>("/hub/doc");


app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
