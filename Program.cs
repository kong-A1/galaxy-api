using galaxy_api.Data.Seed;
using galaxy_api.ExceptionHandlers;
using galaxy_api.OpenApi;
using System.Diagnostics;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using galaxy_api.Extensions;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(o => o
    .AddDocumentTransformer((document, context, ct) =>
    {
        // ปุ่ม Authorize ใน Swagger: วาง access token จาก /auth/login
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
        return Task.CompletedTask;
    })
    .AddOperationTransformer<ErrorExamplesTransformer>());
builder.Services.AddControllers(o =>
    {
        // ชื่อ query และชื่อใน errors เป็น camelCase เหมือน JSON
        o.ModelMetadataDetailsProviders.Add(new CamelCaseBindingMetadataProvider());
        // ทุก endpoint ขึ้นต้นด้วย /api
        o.Conventions.Add(new RoutePrefixConvention("api"));
    })
    // ให้ ErrorMessage และ Display ใน DTO แปลจาก Resources/Messages.*.resx
    .AddDataAnnotationsLocalization(o =>
        o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(Messages)))
    // 400 อัตโนมัติจาก validation ใช้รูปแบบ ErrorResponse
    .ConfigureApiBehaviorOptions(o =>
    {
        // ไม่ให้ [ApiController] สร้าง ProblemDetails เอง (เช่น 415) ให้ StatusCodeErrorHandler ตอบแทน
        o.SuppressMapClientErrors = true;

        o.InvalidModelStateResponseFactory = context =>
        {
            var text = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();

            // ชื่อ parameter ที่รับ body เช่น "request" (error ของมันซ้ำกับ error ของ body จึงไม่ต้องส่ง)
            var bodyParameters = context.ActionDescriptor.Parameters
                .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
                .Select(p => p.Name)
                .ToHashSet();

            var errors = context.ModelState
                .Where(x => x.Value!.Errors.Count > 0 && !bodyParameters.Contains(x.Key))
                .ToDictionary(
                    // "" = ไม่ได้ส่ง body มา
                    x => x.Key == "" ? "$" : x.Key,
                    x => x.Value!.Errors
                        .Select(e =>
                            x.Key == "" ? text[MessageKeys.FieldBodyRequired].Value
                            // JSON ผิดรูปแบบหรือชนิดข้อมูลผิด: ไม่ส่งข้อความภายในของระบบออกไป
                            : e.Exception is not null || x.Key.StartsWith('$') ? text[MessageKeys.FieldInvalidFormat].Value
                            : e.ErrorMessage)
                        .Distinct()
                        .ToArray());

            return new BadRequestObjectResult(
                context.HttpContext.RequestServices.GetRequiredService<ErrorHandling>()
                    .CreateValidation(context.HttpContext, errors));
        };
    });
builder.Services.AddLocalization();

// ข้อความตอนแปลงค่าไม่ได้ เช่น ?page=abc ให้แปลจาก Resources/Messages.*.resx
builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizerFactory>((o, factory) =>
{
    var text = factory.Create(typeof(Messages));
    var m = o.ModelBindingMessageProvider;
    m.SetAttemptedValueIsInvalidAccessor((_, field) => text[MessageKeys.FieldInvalidValue, field]);
    m.SetUnknownValueIsInvalidAccessor(field => text[MessageKeys.FieldInvalidValue, field]);
    m.SetValueMustBeANumberAccessor(field => text[MessageKeys.FieldInvalidValue, field]);
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => text[MessageKeys.FieldInvalidFormat]);
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => text[MessageKeys.FieldInvalidFormat]);
    m.SetNonPropertyValueMustBeANumberAccessor(() => text[MessageKeys.FieldInvalidFormat]);
    m.SetValueIsInvalidAccessor(_ => text[MessageKeys.FieldInvalidFormat]);
    m.SetMissingBindRequiredValueAccessor(field => text[MessageKeys.FieldRequired, field]);
    m.SetMissingKeyOrValueAccessor(() => text[MessageKeys.FieldInvalidFormat]);
    m.SetMissingRequestBodyRequiredValueAccessor(() => text[MessageKeys.FieldBodyRequired]);
    m.SetValueMustNotBeNullAccessor(field => text[MessageKeys.FieldRequired, field]);
});

// 500 กลาง
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddAppServices();
builder.Services.AddAuth();
builder.Services.AddDatabase(builder.Configuration);

var app = builder.Build();

// dotnet run -- seed : ใส่ข้อมูลตั้งต้นแล้วจบ ไม่เปิด API
if (args.Contains("seed"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    return;
}

// เลือกภาษาจาก header Accept-Language: รองรับ th, en ถ้าไม่ส่งหรือไม่รองรับ ใช้ th
string[] languages = ["th", "en"];
app.UseRequestLocalization(o => o
    .SetDefaultCulture("th")
    .AddSupportedCultures(languages)
    .AddSupportedUICultures(languages));

// ต้องอยู่หลัง UseRequestLocalization เพื่อให้ข้อความ error แปลตามภาษาที่ขอ
app.UseExceptionHandler(_ => { });                           // 500: ใช้ GlobalExceptionHandler
app.UseStatusCodePages(StatusCodeErrorHandler.WriteAsync);   // 404/405/415 ที่ไม่มี body

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Galaxy API v1");

        // เลือกภาษา (Accept-Language) ครั้งเดียว วางไว้ใต้ปุ่ม Authorize แล้วแนบให้ทุกคำขอ (จำค่าไว้ในเบราว์เซอร์)
        o.HeadContent = """
            <script>
              window.addEventListener('DOMContentLoaded', function () {
                var select = document.createElement('select');
                select.id = 'lang-select';
                select.title = 'Accept-Language';
                select.style.padding = '4px 8px';
                select.innerHTML = '<option value="th">ภาษา: ไทย (th)</option><option value="en">Language: English (en)</option>';
                select.value = localStorage.getItem('swagger-lang') || 'th';
                select.onchange = function () { localStorage.setItem('swagger-lang', select.value); };

                var box = document.createElement('div');
                box.style.cssText = 'display:flex;justify-content:flex-end;margin-top:10px;';
                box.appendChild(select);

                // Swagger UI วาดหน้าทีหลัง จึงรอจนเจอปุ่ม Authorize และวางใหม่ถ้าถูกวาดทับ
                function place() {
                  var button = document.querySelector('.auth-wrapper');
                  if (button && !box.isConnected) button.parentNode.insertBefore(box, button.nextSibling);
                }
                place();
                new MutationObserver(place).observe(document.body, { childList: true, subtree: true });
              });
            </script>
            """;
        o.UseRequestInterceptor("(req) => { req.headers['Accept-Language'] = localStorage.getItem('swagger-lang') || 'th'; return req; }");
    });
}

app.UseHttpsRedirection();

// ต้องอยู่หลัง UseStatusCodePages เพื่อให้ 401 และ 403 มี body ในรูปแบบ ErrorResponse
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
