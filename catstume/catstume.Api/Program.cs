using System.Text;
using catstume.Api.Authorization;
using catstume.Api.Configuration;
using catstume.Api.Data;
using catstume.Api.Middlewares;
using catstume.Api.Repositories;
using catstume.Api.Services;
using catstume.Api.Services.Ai;
using catstume.Api.Services.Ai.Audit;
using catstume.Api.Services.Ai.Llm;
using catstume.Api.Services.Ai.Tools;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// 1. Nạp file cấu hình .env trước khi khởi tạo WebApplication
EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// 2. Đăng ký các dịch vụ Controller và ProblemDetails
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();

// 3. Đăng ký Database & Service Dependencies (DI)
// Đăng ký Database & Service Auth (PR #40)
builder.Services.AddSingleton<IDatabaseConnectionFactory, DatabaseConnectionFactory>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// U13: kiểm tra tài khoản còn hoạt động / đúng vai trò ở mỗi request có JWT (khóa tài khoản có hiệu lực ngay)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<UserSessionValidator>();

// Đăng ký CSDL & Repositories K12 (Sản phẩm, Biến thể, Tồn kho)
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IVariantRepository, VariantRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>(); // U12 Khách hàng
builder.Services.AddScoped<InventoryRepository>();
builder.Services.AddScoped<IInventoryRepository>(sp => sp.GetRequiredService<InventoryRepository>());
builder.Services.AddScoped<IInventoryTransactionService>(sp => sp.GetRequiredService<InventoryRepository>());
builder.Services.AddScoped<IOrderRepository, OrderRepository>(); // T16 Đơn hàng

// Đăng ký AI Core K14 (LLM client, Tool Registry, RBAC Gate, Audit Hook cho U16)
var llmOptions = LlmOptions.FromEnvironment();
builder.Services.AddSingleton(llmOptions);
builder.Services.AddHttpClient(OpenAiCompatibleLlmClient.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(llmOptions.TimeoutSeconds);
});
if (llmOptions.IsMockProvider)
{
    builder.Services.AddSingleton<ILlmClient, MockLlmClient>();
}
else
{
    builder.Services.AddScoped<ILlmClient, OpenAiCompatibleLlmClient>();
}
// U16: ghi mọi lần AI gọi tool (allowed/denied) xuống bảng ai_audit_logs
builder.Services.AddScoped<IAiAuditLogger, PgAiAuditLogger>();
// Đăng ký các AI Tool (K14: sản phẩm, tồn kho, low-stock; U16/D13/K15 thêm tool bằng AddScoped<IAiTool, ...>)
builder.Services.AddScoped<IAiTool, GetProductsTool>();
builder.Services.AddScoped<IAiTool, GetInventoryTool>();
builder.Services.AddScoped<IAiTool, GetLowStockTool>();
builder.Services.AddScoped<IAiTool, SearchOrdersTool>();      // U16: AllRoles, Sales chỉ đơn của mình
builder.Services.AddScoped<IAiTool, GetCustomerOrdersTool>(); // U16: Admin, Manager, Sales (Warehouse bị chặn)
builder.Services.AddScoped<IAiTool, GetSalesReportTool>();    // D13: Admin, Manager toàn quyền, Sales cá nhân/bán chạy (Warehouse bị chặn)
builder.Services.AddScoped<IAiTool, CreateOrderTool>();        // K15: Admin, Manager, Sales (Warehouse bị chặn, proposal only)
builder.Services.AddScoped<AiToolRegistry>();
builder.Services.AddScoped<IAiChatService, AiChatService>();

// 4. Cấu hình JWT Bearer Authentication & Authorization
string jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY") ?? TokenService.DefaultSecretKey;
string jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? TokenService.DefaultIssuer;
string jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? TokenService.DefaultAudience;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Phục vụ phát triển cục bộ và test mạng nội bộ
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    // Chuẩn hóa phản hồi 401 Unauthorized và 403 Forbidden theo chuẩn RFC 7807 ProblemDetails
    options.Events = new JwtBearerEvents
    {
        // U13: token đúng chữ ký nhưng tài khoản đã bị khóa / đổi vai trò => từ chối (401)
        OnTokenValidated = async context =>
        {
            var validator = context.HttpContext.RequestServices.GetRequiredService<UserSessionValidator>();
            string? error = await validator.ValidateAsync(context.Principal!, context.HttpContext.RequestAborted);
            if (error != null)
            {
                context.Fail(new SessionRevokedException(error));
            }
        },
        OnChallenge = async context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Type = "https://httpstatuses.com/401",
                Title = "Chưa xác thực",
                Status = StatusCodes.Status401Unauthorized,
                Detail = context.AuthenticateFailure is SessionRevokedException revoked
                    ? revoked.Message
                    : "Bạn cần gửi kèm JWT Bearer Token hợp lệ để truy cập tài nguyên này.",
                Instance = context.Request.Path
            };

            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        },
        OnForbidden = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Type = "https://httpstatuses.com/403",
                Title = "Bị từ chối quyền truy cập",
                Status = StatusCodes.Status403Forbidden,
                Detail = "Bạn không có quyền hạn cần thiết để thực hiện thao tác này.",
                Instance = context.Request.Path
            };

            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    };
});

// Đăng ký 5 policy theo vai trò + FallbackPolicy "mặc định phải đăng nhập" (xem Authorization/AuthPolicies.cs)
builder.Services.AddAuthorization(options => options.AddCatstumePolicies());

// 5. Cấu hình Swagger kèm nút "Authorize" hỗ trợ JWT Bearer Token
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Catstume Web API",
        Version = "v1",
        Description = "Hệ thống Web API quản lý bán hàng quần áo Catstume (Kiến trúc 3 tầng - ASP.NET Core 8)"
    });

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

// 6. Cấu hình CORS (cho phép gọi từ WinUI hoặc công cụ bên ngoài)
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

// U18: khóa mặc định nằm công khai trong mã nguồn và lịch sử Git, ai có repo cũng ký được token giả.
// Chỉ chấp nhận cho máy dev; máy demo/nộp bài phải đặt JWT_SECRET_KEY riêng trong .env.
if (jwtSecretKey == TokenService.DefaultSecretKey || jwtSecretKey.StartsWith("replace_with_", StringComparison.Ordinal))
{
    app.Logger.LogWarning(
        "JWT_SECRET_KEY chưa được đặt trong .env, API đang dùng khóa mặc định công khai. " +
        "Hãy đặt một chuỗi ngẫu nhiên >= 32 ký tự (xem docs/task-u18-db-api-setup-guide.md, mục 4).");
}

// 7. Kích hoạt Middleware xử lý lỗi tập trung theo chuẩn RFC 7807 ProblemDetails
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 8. Kích hoạt Swagger UI (cho môi trường Development và kiểm thử cục bộ)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Catstume Web API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors();

// 9. Kích hoạt Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
