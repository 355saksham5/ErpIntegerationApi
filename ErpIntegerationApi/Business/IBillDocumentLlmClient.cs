namespace ErpIntegerationApi.Business;

public interface IBillDocumentLlmClient
{
    Task<string> ExtractDocumentAsync(
        byte[] documentBytes,
        string fileName,
        string contentType,
        string systemPrompt,
        CancellationToken cancellationToken = default);
}