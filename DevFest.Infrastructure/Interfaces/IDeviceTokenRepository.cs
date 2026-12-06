using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IDeviceTokenRepository
{
    Task UpsertAsync(DeviceToken device, CancellationToken ct = default);
    Task<IReadOnlyList<DeviceToken>> FindByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ListStudentUserIdsAsync(CancellationToken ct = default);
    Task RemoveAsync(Guid userId, string token, CancellationToken ct = default);
    Task RemoveTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default);
}
