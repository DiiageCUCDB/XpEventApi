using DevFest.Domain.Dto;

namespace DevFest.Application.Interfaces;

public interface IMediaService
{
    Task<RequestUploadResponse> RequestUploadAsync(Guid ownerId, RequestUploadRequest request, CancellationToken ct = default);
    Task ConfirmUploadAsync(Guid mediaId, Guid ownerId, CancellationToken ct = default);
    Task<DownloadUrlResponse> GetDownloadUrlAsync(Guid mediaId, Guid userId, bool isOrganizer, CancellationToken ct = default);
}
