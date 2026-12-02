namespace galaxy_api.Dtos.Responses;

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,          // อายุของ access token เป็นวินาที
    AuthUserResponse User);

public record AuthUserResponse(Guid Id, string Name, string Email, bool MustChangePassword);
