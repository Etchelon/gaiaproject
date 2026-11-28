using System.Globalization;
using GaiaProject.Core.DataAccess;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Logic;
using GaiaProject.Server;
using GaiaProject.Server.Auth;
using GaiaProject.Server.Games;
using GaiaProject.Server.Json;
using GaiaProject.Server.Recording;
using GaiaProject.Server.Users;

var builder = WebApplication.CreateBuilder(args);
// Every setting is read and checked here: a missing or bad one stops the start, naming it
var settings = ServerSettings.Read(builder.Configuration, builder.Environment);
if (settings.Port is int port)
{
	// Outside Development, when PORT is set: plain HTTP on every interface, behind the host's proxy. Unset, the base
	// image's ASPNETCORE_HTTP_PORTS (8080) decides
	builder.WebHost.UseSetting(WebHostDefaults.HttpPortsKey, port.ToString(CultureInfo.InvariantCulture));
}

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(Supabase(settings));
builder.Services.AddTransient<SupabaseUserDataProvider>();
builder.Services.AddTransient<IProvideUserData, SupabaseUserDataProvider>();
builder.Services.AddTransient<IProvideGameData, SupabaseGameDataProvider>();
builder.Services.AddTransient<UserManager>();
builder.Services.AddTransient<GameManager>();
builder.Services.AddTransient<GamesService>();

builder.Services.AddCors();
builder.Services.AddSupabaseSignIn(settings);
builder.Services.AddAuthorization();
builder.Services.AddScoped<CurrentUser>();
// Development only: record the games played through the API (Recording/)
var recordingDirectory = builder.Configuration["Recording:Directory"]?.Trim();
if (!string.IsNullOrEmpty(recordingDirectory))
{
	builder.Services.AddSingleton(new GameRecorder(Path.GetFullPath(recordingDirectory, builder.Environment.ContentRootPath)));
}
builder.Services.ConfigureHttpJsonOptions(options => ServerJson.Apply(options.SerializerOptions));

var app = builder.Build();
app.Logger.LogInformation(
	"Supabase project {ProjectUrl}; sign-in tokens from issuer {ValidIssuer} for audience {ValidAudience}, checked with the keys at {KeySetUrl}; allowed origins: {AllowedOrigins}",
	settings.ProjectUrl, settings.ValidIssuer, settings.ValidAudience, settings.KeySetUrl, string.Join(", ", settings.AllowedOrigins));

app.UseCors(config =>
{
	config.WithOrigins(settings.AllowedOrigins);
	config.AllowAnyHeader();
	config.AllowAnyMethod();
	config.AllowCredentials();
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.Use(CurrentUser.FromSignIn);

// For the host: the server is up (touches nothing)
app.MapMethods("/healthz", ["GET", "HEAD"], () => "ok");
// For keep-awake pings: the smallest real read through the normal data access (a count of the active games). Outside
// the contract with the website, like /healthz. The error's detail goes to the log, never to the answer
app.MapMethods("/healthz/db", ["GET", "HEAD"], async (IProvideGameData games) =>
{
	try
	{
		await games.CountAllGames(true);
		return Results.Text("ok");
	}
	catch (Exception e)
	{
		app.Logger.LogError(e, "The database health check failed");
		return Results.Text("the database cannot be read", statusCode: StatusCodes.Status503ServiceUnavailable);
	}
});
app.MapUsers();
app.MapGameQueries();
app.MapGameCommands();

app.Run();

static Supabase.Client Supabase(ServerSettings settings)
{
	var supabase = new Supabase.Client(settings.ProjectUrl, settings.SecretKey, new Supabase.SupabaseOptions { AutoConnectRealtime = false });
	// Not awaited, as in the old server
	_ = supabase.InitializeAsync();
	return supabase;
}
