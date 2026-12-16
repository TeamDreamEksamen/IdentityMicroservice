using System.Text;
using AspNetCore.Identity.Mongo;
using IdentityMicroservice.Configuration;
using IdentityMicroservice.Models;
using IdentityMicroservice.RabbitMQ.Producer;
using IdentityMicroservice.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using NLog;
using NLog.Web;
using RabbitMQ.AMQP.Client;
using RabbitMQ.AMQP.Client.Impl;

// Gem Guid'er i MongoDB i standardformatet, så de ser ens ud i alle services
BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

var builder = WebApplication.CreateBuilder(args);

//NLog opsættelse
var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings()
    .GetCurrentClassLogger();
logger.Debug("start min service");

try
{
//NLog services
    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

// ---------- Opretter forbindelse til RabbitMQ ----------
    ConnectionSettings settings = ConnectionSettingsBuilder.Create()
        .Uri(new Uri(builder.Configuration["RabbitMQ:BrokerUri"]))
        .ContainerId("tutorial-send")
        .Build();

    IEnvironment environment = AmqpEnvironment.Create(settings);
    IConnection connection = await environment.CreateConnectionAsync();

// ---------- Opretter IdentityQueue ----------
    IManagement management = connection.Management();
    IQueueSpecification queue = management.Queue("IdentityQueue").Type(QueueType.QUORUM);
    await queue.DeclareAsync();

//Binding til identity
    await management.Exchange("identity-events")
        .Type(ExchangeType.TOPIC)
        .DeclareAsync();

    await management.Binding()
        .SourceExchange("identity-events")
        .DestinationQueue("IdentityQueue")
        .Key("identity.*")
        .BindAsync();

// ---------- Identity med MongoDB (brugere og roller har Guid som id) ----------
    builder.Services.AddIdentityMongoDbProvider<ApplicationUser, ApplicationRole, Guid>(identity =>
    {
        identity.User.RequireUniqueEmail = true; // to brugere kan ikke have samme email
        identity.Password.RequiredLength = 6;
    }, mongo =>
    {
        mongo.ConnectionString = builder.Configuration["MongoDbSettings:ConnectionString"]
                                 ?? throw new InvalidOperationException("MongoDbSettings:ConnectionString mangler");
    });

// ---------- JWT ----------
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
    var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
                      ?? throw new InvalidOperationException("JwtSettings mangler");

// Nøglen må ikke stå i koden. Den skal komme fra user-secrets eller en miljøvariabel
    if (string.IsNullOrWhiteSpace(jwtSettings.Key) || jwtSettings.Key.Length < 32)
        throw new InvalidOperationException(
            "JwtSettings:Key mangler eller er under 32 tegn. Sæt miljøvariablen JwtSettings__Key");

    builder.Services.AddAuthentication(options =>
        {
            // Brug JWT i stedet for cookies (Identity bruger ellers cookies som standard)
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false; // behold claim-navnene "role", "name" og "sub"
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true, // afvis udløbne tokens
                ClockSkew = TimeSpan.Zero, // udløber præcis efter 60 min
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
                RoleClaimType = "role",
                NameClaimType = "name"
            };
        });

    builder.Services.AddAuthorization();

// ---------- Egne services ----------
    builder.Services.AddScoped<ITokenService, TokenService>();
    builder.Services.AddScoped<IAuthService, AuthService>();

//Rabbit services
    builder.Services.AddSingleton(connection);
    builder.Services.AddSingleton<IProducer, IdentityProducer>();

    builder.Services.AddControllers();
    builder.Services.AddOpenApi();

    var app = builder.Build();

// Opret roller og første Admin ved opstart
    await DataSeeder.SeedAsync(app.Services, app.Configuration);

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.UseHttpsRedirection();
    app.UseAuthentication(); // "Hvem er du?" (læser tokenet)
    app.UseAuthorization(); // "Må du det her?" (tjekker roller)
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Stopped program because of exception");
    throw;
}
finally
{
    NLog.LogManager.Shutdown();
}