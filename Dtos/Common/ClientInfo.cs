namespace galaxy_api.Dtos.Common;

// ข้อมูลของ client ที่เรียก (เก็บไว้กับ refresh token เพื่อตรวจย้อนหลัง)
public record ClientInfo(string? Ip, string? UserAgent);
