using System.ComponentModel.DataAnnotations;
using DisplayAttribute = System.ComponentModel.DataAnnotations.DisplayAttribute;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Localization;
using Microsoft.OpenApi;

namespace galaxy_api.OpenApi;

// เพิ่ม response ของ error พร้อมตัวอย่าง ให้ทุก endpoint ใน Swagger
public class ErrorExamplesTransformer(IStringLocalizerFactory factory) : IOpenApiOperationTransformer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        var declared = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<ApiErrorsAttribute>().FirstOrDefault();

        var errors = new List<(ErrorStatus Error, string? Resource)>();

        var hasInput = context.Description.ParameterDescriptions
            .Any(p => p.Source.Id is "Body" or "Query");
        if (hasInput) errors.Add((ErrorStatus.ValidationFailed, null));

        if (declared is not null)
            errors.AddRange(declared.ErrorNames.Select(n => (ErrorStatus.FromName(n), (string?)declared.Resource)));

        errors.Add((ErrorStatus.InternalError, null));

        // ตัวอย่างเป็นภาษาไทย (ค่าเริ่มต้นของ API)
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo("th");
        try
        {
            var text = factory.Create(typeof(Messages));
            var schema = await context.GetOrCreateSchemaAsync(typeof(ErrorResponse), null, ct);

            operation.Responses ??= [];
            foreach (var group in errors.GroupBy(e => e.Error.Status))
            {
                var examples = new Dictionary<string, IOpenApiExample>();
                foreach (var (error, resource) in group)
                {
                    var code = error.Code;
                    var message = resource is null ? text[code].Value : text[code, text[resource].Value].Value;
                    var sample = new ErrorResponse(
                        group.Key, code, message,
                        error == ErrorStatus.AlreadyExists ? text[MessageKeys.DuplicateValues, "admin"].Value : null,
                        error == ErrorStatus.ValidationFailed ? ValidationExample(context, text) : null,
                        "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00");

                    examples[code] = new OpenApiExample
                    {
                        Summary = message,
                        Value = JsonSerializer.SerializeToNode(sample, Json)
                    };
                }

                operation.Responses[group.Key.ToString()] = new OpenApiResponse
                {
                    Description = ReasonPhrase(group.Key),
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["application/json"] = new() { Schema = schema, Examples = examples }
                    }
                };
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    // ตัวอย่าง errors ของ 400: ใช้ field แรกที่มีกติกา validation ของ endpoint นั้น
    private static Dictionary<string, string[]>? ValidationExample(
        OpenApiOperationTransformerContext context, IStringLocalizer text)
    {
        foreach (var p in context.Description.ParameterDescriptions)
        {
            if (p.Source.Id == "Query")
            {
                // query แบบ object เช่น PageRequest: แต่ละ property เป็น parameter หนึ่งตัว
                var metadata = p.ModelMetadata;
                var property = metadata?.ContainerType?.GetProperty(metadata.PropertyName ?? "");
                var message = property is null ? null : RuleMessage(property, text);
                if (message is not null) return new() { [p.Name] = [message] };
            }
            else if (p.Source.Id == "Body")
            {
                foreach (var property in p.Type.GetProperties())
                {
                    var message = RuleMessage(property, text);
                    if (message is not null) return new() { [JsonNamingPolicy.CamelCase.ConvertName(property.Name)] = [message] };
                }
            }
        }

        return null;
    }

    // ข้อความของกติกาแรกของ property ในภาษาของตัวอย่าง
    private static string? RuleMessage(PropertyInfo property, IStringLocalizer text)
    {
        var displayKey = property.GetCustomAttribute<DisplayAttribute>()?.Name;
        var name = displayKey is null ? property.Name : text[displayKey].Value;

        foreach (var rule in property.GetCustomAttributes<ValidationAttribute>())
        {
            if (rule.ErrorMessage is null) continue;

            object[] args = rule switch
            {
                RangeAttribute r => [name, r.Minimum, r.Maximum],
                StringLengthAttribute s => [name, s.MaximumLength, s.MinimumLength],
                MinLengthAttribute m => [name, m.Length],
                MaxLengthAttribute m => [name, m.Length],
                _ => [name]
            };

            return text[rule.ErrorMessage, args].Value;
        }

        return null;
    }

    private static string ReasonPhrase(int status) =>
        Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);
}
