using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Infrastructure.Auth;
using WebObserver.CoreApi.Infrastructure.Data;
using WebObserver.CoreApi.Infrastructure.Notifications;
using WebObserver.CoreApi.Infrastructure.S3;
using WebObserver.CoreApi.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddData(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddS3(builder.Configuration);
builder.Services.AddNotifications(builder.Configuration);
builder.Services.AddFeatures();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "WebObserver.CoreApi v1"));
}

using var scope = app.Services.CreateScope();
await scope.ServiceProvider.GetRequiredService<WriteDbContext>().Database.MigrateAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapEndpoints(app.Services);

app.Run();
