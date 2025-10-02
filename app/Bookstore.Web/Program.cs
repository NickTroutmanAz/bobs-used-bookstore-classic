
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data.Entity.SqlServer;
using System.Data.Entity;
using Newtonsoft.Json;

namespace Bookstore.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add connection string from Web.config
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Add services to the container
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });
            builder.Services.AddRazorPages();

            // Add logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Configure EntityFramework with connection string from Web.config
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection") ??
                "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

            // Add app settings from Web.config
            builder.Services.Configure<AppSettings>(options =>
            {
                options.Environment = builder.Configuration["Environment"] ?? "Development";
                options.ServicesAuthentication = builder.Configuration["Services/Authentication"] ?? "local";
                options.ServicesDatabase = builder.Configuration["Services/Database"] ?? "local";
                options.ServicesFileService = builder.Configuration["Services/FileService"] ?? "local";
                options.ServicesImageValidationService = builder.Configuration["Services/ImageValidationService"] ?? "local";
                options.ServicesLoggingService = builder.Configuration["Services/LoggingService"] ?? "local";
                options.AuthenticationCognitoLocalClientId = builder.Configuration["Authentication/Cognito/LocalClientId"];
                options.AuthenticationCognitoAppRunnerClientId = builder.Configuration["Authentication/Cognito/AppRunnerClientId"];
                options.AuthenticationCognitoMetadataAddress = builder.Configuration["Authentication/Cognito/MetadataAddress"];
                options.AuthenticationCognitoCognitoDomain = builder.Configuration["Authentication/Cognito/CognitoDomain"];
                options.FilesBucketName = builder.Configuration["Files/BucketName"];
                options.FilesCloudFrontDomain = builder.Configuration["Files/CloudFrontDomain"];
            });

            // Add session if needed
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(20);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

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

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseSession();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapRazorPages();
                endpoints.MapAreaControllerRoute(
                    name: "areas",
                    areaName: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
            });

            // Global error handling
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetService<ILogger<Program>>();
                    logger?.LogError(ex, "An unhandled exception occurred");
                    throw;
                }
            });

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
        public string AuthenticationCognitoLocalClientId { get; set; }
        public string AuthenticationCognitoAppRunnerClientId { get; set; }
        public string AuthenticationCognitoMetadataAddress { get; set; }
        public string AuthenticationCognitoCognitoDomain { get; set; }
        public string FilesBucketName { get; set; }
        public string FilesCloudFrontDomain { get; set; }
    }
}
