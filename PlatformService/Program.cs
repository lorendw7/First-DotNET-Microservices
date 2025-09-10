using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using PlatformService.AsyncDataServices;
using PlatformService.Data;
using PlatformService.SyncDataServices.Grpc;
using PlatformService.SyncDataServices.Http;

var builder = WebApplication.CreateBuilder(args);


// 从 builder.Environment 获取 IWebHostEnvironment 实例
IWebHostEnvironment env = builder.Environment;

if (env.IsProduction())
{
    Console.WriteLine("--> Use SqlServer Db");
    _ = builder.Services.AddDbContext<AppDbContext>(opt =>
        opt.UseSqlServer(builder.Configuration.GetConnectionString("PlatformsConn")));
}
else
{
    Console.WriteLine("--> Use InMem Db");
    _ = builder.Services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("InMem"));
}

builder.Services.AddScoped<IPlatformRepo, PlatformRepo>();

builder.Services.AddHttpClient<ICommandDataClient, HttpCommandDataClient>();

builder.Services.AddSingleton<IMessageBusClient, MessageBusClient>();

builder.Services.AddGrpc();

builder.Services.AddControllers();

builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());


var app = builder.Build();

app.UseRouting();

app.UseAuthentication();

// 配置 gRPC 服务
app.MapGrpcService<GrpcPlatformService>();

// 配置 MVC 控制器
app.MapControllers();

// 配置 Proto 文件端点
app.MapGet("/Protos/Platforms.proto", async context =>
{
    await context.Response.WriteAsync(await File.ReadAllTextAsync("Protos/Platforms.proto"));
});


PrepDb.PrepPopulation(app, env.IsProduction());

app.Run();
