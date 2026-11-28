using GaiaProject.Core.DataAccess;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Logic;
using GaiaProject.Server.Auth;
using GaiaProject.Server.Games;
using GaiaProject.Server.Json;
using GaiaProject.Server.Live;
using GaiaProject.Server.Recording;
using GaiaProject.Server.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton(Supabase(builder.Configuration));
builder.Services.AddTransient<SupabaseUserDataProvider>();
builder.Services.AddTransient<IProvideUserData, SupabaseUserDataProvider>();
builder.Services.AddTransient<SupabaseGameDataProvider>();
builder.Services.AddTransient<CachedGameDataProvider>();
builder.Services.AddTransient<IProvideGameData, CachedGameDataProvider>();
builder.Services.AddTransient<UserManager>();
builder.Services.AddTransient<GameManager>();
builder.Services.AddTransient<GamesService>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<ActiveGamesRegistry>();
builder.Services.AddSingleton<ActiveUsersRegistry>();
builder.Services.AddSingleton<IGameAnnouncer, HubAnnouncer>();

builder.Services.AddCors();
builder.Services.AddSupabaseSignIn(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddScoped<CurrentUser>();
// Development only: record the games played through the API (Recording/)
var recordingDirectory = builder.Configuration["Recording:Directory"];
if (!string.IsNullOrEmpty(recordingDirectory))
{
	builder.Services.AddSingleton(new GameRecorder(Path.GetFullPath(recordingDirectory, builder.Environment.ContentRootPath)));
}
builder.Services.ConfigureHttpJsonOptions(options => ServerJson.Apply(options.SerializerOptions));

var app = builder.Build();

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
app.Use(CurrentUser.FromSignIn);

app.MapUsers();
app.MapGameQueries();
app.MapGameCommands();
app.MapHub<GaiaHub>("hubs/gaia");

app.Run();

static Supabase.Client Supabase(IConfiguration configuration)
{
	var url = configuration["Database:ProjectUrl"] ?? throw new ArgumentNullException("Database:ProjectUrl is required");
	var key = configuration["Database:SecretKey"] ?? throw new ArgumentNullException("Database:SecretKey is required");
	var supabase = new Supabase.Client(url, key, new Supabase.SupabaseOptions { AutoConnectRealtime = false });
	// Not awaited, as in the old server
	_ = supabase.InitializeAsync();
	return supabase;
}
