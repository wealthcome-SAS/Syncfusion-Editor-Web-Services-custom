using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EJ2APIServices
{
    public class Startup
    {
        readonly string CorsPolicy = "AllowAllOrigins";

        public Startup(IConfiguration configuration, IWebHostEnvironment env)
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(env.ContentRootPath)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true)
                .AddEnvironmentVariables();

            Configuration = builder.Build();
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();
            services.AddMemoryCache();
            services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = null;
            });

            services.AddCors(options =>
            {
                options.AddPolicy("AllowAllOrigins",
                    builder =>
                    {
                        builder
                            .WithOrigins(
                                "http://localhost:5173",
                                "http://127.0.0.1:5173",
                                "http://localhost:5174",
                                "http://127.0.0.1:5174",
                                "https://pro.preprod.wealthcome.fr",
                                "https://pro.wealthcome.fr",
                                "https://v2.pro.preproduction.wealthcome.fr",
                                "https://pro.staging.aws.wealthcome.fr",
                                "https://pro.preproduction.aws.wealthcome.fr",
                                "https://pro.production.aws.wealthcome.fr"
                            )
                            .AllowAnyMethod()
                            .AllowAnyHeader()
                            .AllowCredentials();
                    });
            });

            services.Configure<GzipCompressionProviderOptions>(options => 
                options.Level = System.IO.Compression.CompressionLevel.Optimal);
            services.AddResponseCompression();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // The deployment sets SYNCFUSION_LICENSE, docker-compose sets SYNCFUSION_LICENSE_KEY.
            string licenseKey = Configuration["SYNCFUSION_LICENSE"] ?? Configuration["SYNCFUSION_LICENSE_KEY"] ?? string.Empty;
            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(licenseKey);

            // No developer exception page, whatever the environment: the service is public,
            // and an error detail helps an attacker. The exception stays in the logs.
            if (!env.IsDevelopment())
            {
                app.UseHsts();
            }

            // Important : UseCors doit être placé entre UseRouting et UseEndpoints
            app.UseRouting();
            app.UseCors("AllowAllOrigins");
            app.UseAuthorization();
            app.UseResponseCompression();
            
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers().RequireCors(CorsPolicy);
            });
        }
    }
}
