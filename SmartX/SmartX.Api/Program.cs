using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Endpoints;
using SmartX.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace SmartX.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });


            builder.Services.AddDbContext<SmartXDbContext>(options =>
                options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));


            builder.Services.AddSingleton<AlertMonitorService>();
            builder.Services.AddSingleton<TelemetryIngestionService>();
            builder.Services.AddSingleton<FileEncryptionService>();
            builder.Services.AddSingleton<RealTimeDataStore>();
            builder.Services.AddSingleton<TelemetryHistoryIndex>();
            builder.Services.AddSingleton<MeshNetworkService>();


            builder.Services.AddScoped<PredictionService>();

            builder.Services.AddHostedService<TelemetryQueueProcessor>();


            builder.Services.AddCors(options =>
            {
                options.AddPolicy("SmartXClientPolicy", policy =>
                {
                    policy.WithOrigins(
                            "http://127.0.0.1:5282") // found these in launchsettings for Client
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });



            // Configure Firebase JWT authentication
            var firebaseProjectId = builder.Configuration["Firebase:ProjectId"]
                ?? throw new InvalidOperationException(
                    "Firebase ProjectId is missing.");

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority =
                        "https://securetoken.google.com/" + firebaseProjectId;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer =
                            "https://securetoken.google.com/" + firebaseProjectId,

                        ValidateAudience = true,
                        ValidAudience = firebaseProjectId,

                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true
                    };
                });

            builder.Services.AddAuthorization();



            var app = builder.Build();


            // Load previously registered sensors into the DeviceRegistry.
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<SmartXDbContext>();

                var dataStore = scope.ServiceProvider
                    .GetRequiredService<RealTimeDataStore>();

                var devices = db.SensorDevices
                    .AsNoTracking()
                    .ToList();

                foreach (var device in devices)
                {
                    dataStore.RegisterDevice(device);
                }
            }



            // Configure the HTTP request pipeline.

            app.UseCors("SmartXClientPolicy");

            // app.UseHttpsRedirection(); // // disabled — HTTP-only local dev, see README

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapAlertEndpoints();
            app.MapSensorEndpoints();
            app.MapTelemetryEndpoints();
            app.MapTelemetryRangeEndpoints();
            app.MapNetworkTopologyEndpoints();
            app.MapDeploymentEndpoints();
            app.MapTelemetryBatchEndpoints();
            app.MapMediaEndpoints();
            app.MapCommandEndpoints();
            app.MapSearchHistoryEndpoints();
            app.MapPredictionEndpoints();
            app.MapDeviceImportEndpoints();

            app.Run();
        }
    }
}
