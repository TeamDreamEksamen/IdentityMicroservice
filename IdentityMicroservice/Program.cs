using System.Text;
using AspNetCore.Identity.Mongo;
using AspNetCore.Identity.Mongo.Model;
using IdentityMicroservice.Configuration;
using IdentityMicroservice.Models;
using IdentityMicroservice.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Identity med MongoDB 
builder.Services.AddIdentityMongoDbProvider<ApplicationUser, MongoRole>(identity =>
{
    identity.User.RequireUniqueEmail = true;   // to brugere kan ikke have samme email
    identity.Password.RequiredLength = 6;
}, mongo =>
{
    mongo.ConnectionString = builder.Configuration["MongoDbSettings:ConnectionString"]
        ?? throw new InvalidOperationException("MongoDbSettings:ConnectionString mangler");
});

// JWT 
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JwtSettings mangler");

builder.Services.AddAuthentication(options =>
{
    // Brug JWT i stedet for cookies (Identity bruger ellers cookies som standard)
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;   // behold claim-navnene "role", "name" og "sub"
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = true,                 // afvis udløbne tokens
        ClockSkew = TimeSpan.Zero,               // udløber præcis efter 60 min
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
        RoleClaimType = "role",
        NameClaimType = "name"
    };
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    

// Egne services 
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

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
app.UseAuthentication();   // "Hvem er du?" (læser tokenet)
app.UseAuthorization();    // "Må du det her?" (tjekker roller)
app.MapControllers();

app.Run();