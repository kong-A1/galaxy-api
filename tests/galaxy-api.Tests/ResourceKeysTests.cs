using System.Reflection;
using System.Xml.Linq;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;

namespace galaxy_api.Tests;

// ทุกชื่อใน ErrorCodes และ MessageKeys ต้องมีคำแปลครบทั้งไทยและอังกฤษ
// และไม่มีคำแปลที่ไม่มีใครใช้
public class ResourceKeysTests
{
    public static TheoryData<string> Languages => new() { "th", "en" };

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryConstantHasATranslation(string language)
    {
        var missing = AllConstants().Except(ResxKeys(language)).Order().ToList();

        Assert.Empty(missing);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryTranslationIsUsedByAConstant(string language)
    {
        var unused = ResxKeys(language).Except(AllConstants()).Order().ToList();

        Assert.Empty(unused);
    }

    private static HashSet<string> AllConstants() =>
        [.. Constants(typeof(ErrorCodes)), .. Constants(typeof(MessageKeys))];

    private static IEnumerable<string> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

    private static HashSet<string> ResxKeys(string language)
    {
        var path = Path.Combine(RepositoryRoot(), "Resources", $"Messages.{language}.resx");
        return XDocument.Load(path).Root!
            .Elements("data")
            .Select(e => (string)e.Attribute("name")!)
            .ToHashSet();
    }

    // โฟลเดอร์ที่มี galaxy-api.csproj
    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "galaxy-api.csproj")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("galaxy-api.csproj not found.");
    }
}
