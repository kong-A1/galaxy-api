namespace galaxy_api.Extensions;

public static class StringExtensions
{
    // ตัดช่องว่างหัวท้าย ถ้าไม่มีค่าหรือมีแต่ช่องว่าง คืน null
    public static string? TrimToNull(this string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // ทำให้ % และ _ ในคำค้นหาถูกค้นเป็นตัวอักษรจริงใน LIKE / ILIKE (ใช้คู่กับตัว escape \)
    public static string EscapeLike(this string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
