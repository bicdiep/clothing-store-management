using catstume.Api.Configuration;
using catstume.Api.Data;
using catstume.Api.Middlewares;
using catstume.Api.Repositories;
using catstume.Api.Services;
using Microsoft.OpenApi.Models;

// 1. Nạp file cấu hình .env trước khi khởi tạo WebApplication
EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// 2. Đăng ký các dịch vụ Controller và ProblemDetails
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();

// Đăng ký dịch vụ CSDL và Repositories (Task K12 - Sản phẩm, Biến thể, Tồn kho)
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IVariantRepository, VariantRepository>();
builder.Services.AddScoped<InventoryRepository>();
builder.Services.AddScoped<IInventoryRepository>(sp => sp.GetRequiredService<InventoryRepository>());
builder.Services.AddScoped<IInventoryTransactionService>(sp => sp.GetRequiredService<InventoryRepository>());

// 3. Cấu hình Swagger kèm nút "Authorize" hỗ trợ JWT Bearer Token
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Catstume Web API",
        Version = "v1",
        Description = "Hệ thống Web API quản lý bán hàng quần áo Catstume (Kiến trúc 3 tầng - ASP.NET Core 8)"
    });

    // Định nghĩa cơ chế xác thực JWT Bearer trong Swagger UI
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập mã JWT token của bạn (ví dụ: eyJhbGciOi...)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// 4. Cấu hình CORS (cho phép gọi từ WinUI hoặc công cụ bên ngoài)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// 5. Kích hoạt Middleware xử lý lỗi tập trung theo chuẩn RFC 7807 ProblemDetails
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 6. Kích hoạt Swagger UI (cho môi trường Development và kiểm thử cục bộ)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Catstume Web API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors();

// Sẵn sàng cho tầng Authentication & Authorization (sẽ hoàn thiện ở T14, T15)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
