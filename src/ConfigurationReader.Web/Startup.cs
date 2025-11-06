using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ConfigurationReader.Web.Data;
using ConfigurationReader.Web.Services;

namespace ConfigurationReader.Web
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<ConfigurationDbContext>(options =>
                options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

            services.AddSingleton(sp =>
            {
                var rabbitMqHost = Configuration["RabbitMQ:Host"] ?? "localhost";
                var rabbitMqUsername = Configuration["RabbitMQ:Username"] ?? "admin";
                var rabbitMqPassword = Configuration["RabbitMQ:Password"] ?? "admin123";
                
                return new RabbitMqPublisher(rabbitMqHost, rabbitMqUsername, rabbitMqPassword);
            });

            services.AddControllersWithViews();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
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

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Configuration}/{action=Index}/{id?}");
            });
        }
    }
}

