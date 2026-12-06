using DevFest.Domain.Dto;

namespace DevFest.Application.Interfaces;

public interface IAuthService
{
    Task<SessionResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<SessionResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<SessionResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task LogoutAsync(RefreshRequest request, CancellationToken ct = default);
    Task<SessionUserResponse> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
