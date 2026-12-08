using ErpAuthorization.Api.Realtime;
using ErpAuthorization.Application;
using ErpAuthorization.Infrastructure;

namespace ErpAuthorization.Api;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        try
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services
                .AddApplication()
                .AddInfrastructure(builder.Configuration)
                .AddPresentation(builder.Configuration);

            var app = builder.Build();

            app.WarmUpPermissionCache();

            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseHttpsRedirection();
            }

            app.UseCors(ApiEndpoints.AngularCorsPolicy);
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.MapHub<AuthorizationHub>(ApiEndpoints.AuthorizationHub);

            await app.RunAsync();
        }
        catch (Exception ex)
        {
            throw;
        }
    }
}