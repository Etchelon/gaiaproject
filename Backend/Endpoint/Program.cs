using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using AutoMapper;
using GaiaProject.Common.Database;
using GaiaProject.Core.DataAccess;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Logic;
using GaiaProject.Endpoint.Authentication;
using GaiaProject.Endpoint.Hubs;
using GaiaProject.Endpoint.Recording;
using GaiaProject.Endpoint.Utils;
using GaiaProject.Endpoint.WorkerServices;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddMemoryCache();

// Configure the DB
ConfigureSupabase(builder.Services, builder.Configuration);

// Configure Authentication
ConfigureAuthentication(builder.Services, builder.Configuration);

builder.Services.AddSingleton<IClaimsTransformation, ApplicationUserFactory>();

builder.Services.AddLogging();
builder.Services
    .AddControllers()
    .AddNewtonsoftJson(opt =>
    {
        opt.SerializerSettings.TypeNameHandling = TypeNameHandling.Auto;
        opt.SerializerSettings.MaxDepth = 1024;
    });

builder.Services.AddSignalR();
builder.Services.AddAutoMapper(typeof(GaiaProject.Endpoint.Mapping.Profiles).Assembly);

// Register application services
builder.Services.AddSingleton(builder.Services);
builder.Services.AddTransient<SupabaseUserDataProvider>();
builder.Services.AddTransient<IProvideUserData, SupabaseUserDataProvider>();
builder.Services.AddTransient<SupabaseGameDataProvider>();
builder.Services.AddTransient<CachedGameDataProvider>();
builder.Services.AddTransient<IProvideGameData, CachedGameDataProvider>();
builder.Services.AddSingleton(serviceProvider =>
{
    var logger = serviceProvider.GetRequiredService<ILogger<ActiveGamesRegistry>>();
    return new ActiveGamesRegistry(logger);
});
builder.Services.AddSingleton(serviceProvider => new ActiveUsersRegistry());
builder.Services.AddTransient<GameManager>();
builder.Services.AddTransient<UserManager>();
builder.Services.AddTransient<GamesWorkerService>();
builder.Services.AddTransient(_ => new MapService(4, GaiaProject.Engine.Enums.MapShape.Standard4P));

// Development only: record the games played through the API (Backend/Endpoint/Recording)
var recordingDirectory = builder.Configuration["Recording:Directory"];
if (!string.IsNullOrEmpty(recordingDirectory))
{
    builder.Services.AddSingleton(new GameRecorder(Path.GetFullPath(recordingDirectory, builder.Environment.ContentRootPath)));
    builder.Services.Configure<MvcOptions>(options => options.Filters.Add<RecordingFilter>());
}

var app = builder.Build();

var mapper = app.Services.GetRequiredService<IMapper>();
mapper.ConfigurationProvider.AssertConfigurationIsValid();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseCors(config =>
{
    config.WithOrigins("https://localhost:3000", "https://192.168.1.*:3000", "capacitor://localhost", "http://localhost", "http://localhost:3000", "http://127.0.0.1:3000");
    config.AllowAnyHeader();
    config.AllowAnyMethod();
    config.AllowCredentials();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<GaiaHub>("hubs/gaia");
app.MapControllers();

app.Run();

static void ConfigureSupabase(IServiceCollection services, IConfiguration configuration)
{
    var url = configuration["Database:ProjectUrl"] ?? throw new ArgumentNullException("Database:ProjectUrl is required");
    var key = configuration["Database:SecretKey"] ?? throw new ArgumentNullException("Database:SecretKey is required");
    var options = new Supabase.SupabaseOptions
    {
        AutoConnectRealtime = false
    };

    var supabase = new Supabase.Client(url, key, options);
    supabase.InitializeAsync();
    services.AddSingleton(supabase);
}

static void ConfigureAuthentication(IServiceCollection services, IConfiguration configuration)
{
    var projectUrl = configuration["Database:ProjectUrl"] ?? throw new ArgumentNullException("Database:ProjectUrl is required");
    var signingKeys = new SupabaseSigningKeys(new HttpClient { Timeout = TimeSpan.FromSeconds(10) }, $"{projectUrl}/auth/v1/.well-known/jwks.json");

    services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new()
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKeyResolver = (_, _, kid, _) => signingKeys.Resolve(kid),
                ValidAudience = configuration["Authentication:ValidAudience"],
                ValidIssuer = configuration["Authentication:ValidIssuer"],
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // If the request is not for a hub, pass through
                    var path = context.HttpContext.Request.Path;
                    if (!path.StartsWithSegments("/hubs"))
                    {
                        return Task.CompletedTask;
                    }

                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                },
            };
        });
    services.AddSingleton<IAuthorizationHandler, HasScopeHandler>();
}
