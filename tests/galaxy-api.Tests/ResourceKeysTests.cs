using System.Reflection;
using System.Xml.Linq;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;

namespace galaxy_api.Tests;

// ทุก error ใน ErrorStatus และชื่อใน MessageKeys ต้องมีคำแปลครบทั้งไทยและอังกฤษ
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

    // code ห้ามซ้ำ (ใช้เป็นชื่อข้อความ) และ status ต้องเป็น 4xx/5xx
    [Fact]
    public void ErrorStatusCodesAreUnique_AndAreErrorStatuses()
    {
        var codes = ErrorStatus.All.Select(e => e.Code).ToList();

        Assert.NotEmpty(codes);
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(ErrorStatus.All, e => Assert.InRange(e.Status, 400, 599));
    }

    // [ApiErrors(nameof(ErrorStatus.X))] ต้องหาเจอ
    [Fact]
    public void FromName_FindsEveryMember_AndRejectsUnknown()
    {
        foreach (var error in ErrorStatus.All)
        {
            Assert.Same(error, ErrorStatus.FromName(typeof(ErrorStatus).GetFields()
                .Single(f => f.GetValue(null) == (object)error).Name));
        }

        Assert.Throws<ArgumentException>(() => ErrorStatus.FromName("Nope"));
    }

    private static HashSet<string> AllConstants() =>
        [.. ErrorStatus.All.Select(e => e.Code), .. Constants(typeof(MessageKeys))];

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
