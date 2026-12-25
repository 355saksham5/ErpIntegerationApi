using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public interface IVoiceBillMatchingService
{
    Task<VoiceBillMatchingResponseDto> MatchAsync(
        VoiceBillMatchingRequestDto request,
        CancellationToken cancellationToken = default);
}