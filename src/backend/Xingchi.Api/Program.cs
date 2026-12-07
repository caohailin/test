using Microsoft.EntityFrameworkCore;
using Xingchi.Application.Services;
using Xingchi.Domain.Services;
using Xingchi.Infrastructure.Persistence;
using Xingchi.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// 数据层：PostgreSQL + EF Core ORM（BR-2-02 / BR-2-03）
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("未配置 DefaultConnection 数据库连接字符串。");
builder.Services.AddDbContext<XingchiDbContext>(options =>
    options.UseNpgsql(connectionString, b => b.MigrationsAssembly("Xingchi.Infrastructure")));

// 领域服务与平台能力（BR-3-02 / BR-3-03）
builder.Services.AddScoped<INumberService, NumberService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IMetadataService, MetadataService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 纯静态前端可通过 file:// 或任意本地静态服务器打开；仅开发环境放宽来源（BR-6-01 权限仍由后端强制）
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCors", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("DevCors");
}

app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "xingchi-api" }));

app.Run();
