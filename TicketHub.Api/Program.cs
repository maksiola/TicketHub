// Start aplikacji: tworzy obiekty i łączy je ze sobą.
using Amazon;
using Amazon.DynamoDBv2;
using Microsoft.OpenApi;
using TicketHub.Api.Controllers;
using TicketHub.Api.Data;
using TicketHub.Api.Repositories;
using TicketHub.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Pusta nazwa tabeli = praca na własnym komputerze, bez AWS.
var ticketsTable = config["TicketsTable"];
var isLocal = string.IsNullOrEmpty(ticketsTable);

builder.Services.AddControllers();
builder.Services.AddSwaggerGen(o =>
{
    // Przycisk "Authorize" w Swaggerze, do wpisania klucza administratora.
    o.AddSecurityDefinition("AdminKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = AdminKeyAttribute.HeaderName
    });
    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("AdminKey", document)] = []
    });
});

// Strona leży na S3, czyli pod innym adresem niż API. Bez CORS przeglądarka
// zablokowałaby jej zapytania.
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(config["FrontendOrigin"]!).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddSingleton(new DatabaseConfig(config["Database:Primary"]!, config["Database:Replica"]!));
builder.Services.AddSingleton(new PosterStorage(config["PostersDirectory"]!));
builder.Services.AddSingleton<EventRepository>();
builder.Services.AddSingleton<OrderRepository>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddSingleton<EventAdminService>();
builder.Services.AddSingleton<DatabaseSeeder>();

if (isLocal)
    builder.Services.AddSingleton<ITicketRegistry, LocalTicketRegistry>();
else
    // Bez kluczy w kodzie: na EC2 uprawnienia daje rola IAM.
    builder.Services.AddSingleton<ITicketRegistry>(new TicketRegistry(
        new AmazonDynamoDBClient(RegionEndpoint.GetBySystemName(config["AwsRegion"])), ticketsTable!));

var app = builder.Build();

// Lokalnie baza tworzy się sama. Na AWS uruchom raz, na jednym serwerze, z --seed.
var seedOnly = args.Contains("--seed");
if (isLocal || seedOnly)
    await app.Services.GetRequiredService<DatabaseSeeder>().SeedAsync();
if (seedOnly) return;

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();
app.Run();
