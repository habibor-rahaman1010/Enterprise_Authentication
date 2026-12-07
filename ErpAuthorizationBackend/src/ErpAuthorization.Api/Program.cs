using ErpAuthorization.Api;
using ErpAuthorization.Api.Realtime;
using ErpAuthorization.Application;
using ErpAuthorization.Infrastructure;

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

app.Run();
