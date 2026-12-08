using System.Text;
using System.Text.Json;
using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Endpoints;
using CargoFlow.Helpers;
using CargoFlow.Services;
using CargoFlow.Services.Offers;
using CargoFlow.Services.ShipmentAssignmentServices;
using CargoFlow.Services.Shipments;
using CargoFlow.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder();
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder
    .Services.AddOptions<FileStorageOptions>()
    .Bind(builder.Configuration.GetSection(FileStorageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddDbContext<CargoFlowDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CargoFlow"))
);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});
builder.Services.AddSingleton<IReferenceData, ReferenceData>();
builder.Services.AddScoped<IRecipientsReferenceData, RecipientsReferenceData>();
builder.Services.AddScoped<IPendingDocumentDeletionService, PendingDocumentDeletionService>();
builder.Services.AddScoped<IOfferExpirationService, OfferExpirationService>();

// Domain Services
builder.Services.AddScoped<IShipmentStatusHistoryService, ShipmentStatusHistoryService>();
builder.Services.AddScoped<IWeightTypeService, WeightTypeService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAddressService, AddressService>();

// Offer Services
builder.Services.AddScoped<IAwardOfferService, AwardOfferService>();
builder.Services.AddScoped<ICancelOfferService, CancelOfferService>();
builder.Services.AddScoped<IOfferExpirationService, OfferExpirationService>();
builder.Services.AddScoped<IOfferService, OfferService>();
builder.Services.AddScoped<IOfferStateService, OfferStateService>();
builder.Services.AddScoped<ISubmitOfferService, SubmitOfferService>();
builder.Services.AddScoped<IWithdrawOfferService, WithdrawOfferService>();

// Shipment Services
builder.Services.AddScoped<ICancelShipmentService, CancelShipmentService>();
builder.Services.AddScoped<ICreateShipmentService, CreateShipmentService>();
builder.Services.AddScoped<
    IDeliverShipmentOrchestratorService,
    DeliverShipmentOrchestratorService
>();
builder.Services.AddScoped<IOpenForOffersService, OpenForOffersService>();
builder.Services.AddScoped<IShipmentService, ShipmentService>();
builder.Services.AddScoped<IShipmentStatusChangeService, ShipmentStatusChangeService>();
builder.Services.AddScoped<IShipmentStatusService, ShipmentStatusService>();
builder.Services.AddScoped<IStartShipmentOrchestratorService, StartShipmentOrchestratorService>();

// Shipment Assignment Services
builder.Services.AddScoped<IChangeAssignmentServices, ChangeAssignmentServices>();
builder.Services.AddScoped<IShipmentAssignmentService, ShipmentAssignmentService>();
builder.Services.AddScoped<
    ICancelShipmentAssignmentOrchestratorService,
    CancelShipmentAssignmentOrchestratorService
>();

builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddHostedService<OfferExpirationWorker>();
builder.Services.AddHostedService<PendingDocumentDeletionWorker>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddValidation();

builder
    .Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<CargoFlowDbContext>()
    .AddDefaultTokenProviders();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);

builder
    .Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidAudience = jwtSettings["Audience"],
            ValidIssuer = jwtSettings["Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(secretKey),
            ClockSkew = TimeSpan.Zero,
        };
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddAuthorization();

var app = builder.Build();

var group = app.MapGroup("/api").RequireAuthorization();

group.MapGroup("/weight-types").MapWeightTypeEndpoints();
group.MapGroup("/customers").MapCustomerEndpoints();

group
    .MapGroup("/shipments")
    .MapShipmentEndpoints()
    .MapOfferEndpoints()
    .MapShipmentDocumentEndpoint()
    .MapTrackingEventEndpoints()
    .MapShipmentAssignmentEndpoints();

group.MapGroup("/notifications").MapNotificationsEndpoints();

group.MapGroup("/auth").MapAuthEndpoints().AllowAnonymous();

app.UseExceptionHandler();

// app.UseExceptionHandler(errorApp =>
//     errorApp.Run(async context =>
//     {
//         var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
//         if (exception is InvalidOperationException)
//         {
//             context.Response.StatusCode = StatusCodes.Status500InternalServerError;
//             await context.Response.WriteAsJsonAsync(
//                 new
//                 {
//                     statusCode = StatusCodes.Status500InternalServerError,
//                     title = "Server Configuration Error",
//                     detail = exception.Message,
//                 }
//             );
//         }
//     })
// );

app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;
    try
    {
        var context = serviceProvider.GetRequiredService<CargoFlowDbContext>();
        await context.Database.MigrateAsync();

        await IdentitySeeder.SeedRolesAsync(serviceProvider);
    }
    catch (Exception ex)
    {
        var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(
            ex,
            "An error occur while migrating database or seeding roles in the database"
        );
        throw;
    }
}

app.Run();
