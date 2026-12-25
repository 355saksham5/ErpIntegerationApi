using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public interface IVoiceBillInterpretationService
{
    Task<VoiceBillInterpretationResponseDto> InterpretAsync(
        VoiceBillInterpretationRequestDto request,
        CancellationToken cancellationToken = default);
}