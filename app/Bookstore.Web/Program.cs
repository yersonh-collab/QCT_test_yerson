
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data.Entity;
using Newtonsoft.Json;

namespace Bookstore.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add configuration
            builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true);
            builder.Configuration.AddEnvironmentVariables();

            // Add connection strings from Web.config
            builder.Services.AddSingleton(provider => {
                // Configure EntityFramework 6 (not EF Core)
                // The connection string will be read from configuration
                return new System.Data.Entity.DbContext(builder.Configuration.GetConnectionString("BookstoreDatabaseConnection") ?? "name=BookstoreDatabaseConnection");
            });

            // Add services to the container
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            // Add app settings from Web.config
            builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

            // Add logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Register areas
            builder.Services.AddMvc()
                .AddMvcOptions(options =>
                {
                    // Add global filters here if needed
                });

            // Configure Entity Framework (using EF6, not EF Core)
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection");
            if (!string.IsNullOrEmpty(connectionString))
            {
                System.Data.Entity.Database.SetInitializer(new System.Data.Entity.CreateDatabaseIfNotExists<System.Data.Entity.DbContext>());
            }

            var app = builder.Build();

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Global error handling
            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    var exception = exceptionHandlerPathFeature?.Error;

                    logger.LogError(exception, "An unhandled exception occurred");

                    await Task.CompletedTask;
                });
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }

    public class AppSettings
    {
        public string Environment { get; set; }
        public string ServicesAuthentication { get; set; }
        public string ServicesDatabase { get; set; }
        public string ServicesFileService { get; set; }
        public string ServicesImageValidationService { get; set; }
        public string ServicesLoggingService { get; set; }
        public AuthenticationCognitoSettings AuthenticationCognito { get; set; }
        public FilesSettings Files { get; set; }
        public bool ClientValidationEnabled { get; set; } = true;
    }

    public class AuthenticationCognitoSettings
    {
        public string LocalClientId { get; set; }
        public string AppRunnerClientId { get; set; }
        public string MetadataAddress { get; set; }
        public string CognitoDomain { get; set; }
    }

    public class FilesSettings
    {
        public string BucketName { get; set; }
        public string CloudFrontDomain { get; set; }
    }
}
