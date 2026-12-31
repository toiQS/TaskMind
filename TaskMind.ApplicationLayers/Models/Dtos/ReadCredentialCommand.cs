using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Models.Dtos;

public class ReadCredentialCommand(List<InputCredential> credentials) : IRequest<ServiceResult>
{
    public List<InputCredential> Credentials { get; } = credentials;
}

public class ReadCredentialCommandHandler(ILogger<ReadCredentialCommandHandler> logger)
    : IRequestHandler<ReadCredentialCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(ReadCredentialCommand request, CancellationToken cancellationToken)
    {
        var loaded = new Dictionary<string, string>();

        foreach (var credential in request.Credentials)
        {
            var name = GetVariableName(credential.Type);
            if (name is null) return ServiceResult.Failure("Loại thông tin xác thực không được hỗ trợ.");
            try
            {
                loaded[name] = await File.ReadAllTextAsync(credential.Path, Encoding.UTF8, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                logger.LogError(ex, "Không đọc được tệp xác thực {CredentialType}.", credential.Type);
                return ServiceResult.Error("Không đọc được tệp xác thực.");
            }
        }

        // Chỉ gán sau khi đọc đủ mọi tệp, tránh cập nhật dở dang.
        foreach (var (name, value) in loaded)
            Environment.SetEnvironmentVariable(name, value);

        logger.LogInformation("Đã nạp {Count} thông tin xác thực.", loaded.Count);
        return ServiceResult.Success();
    }

    private static string? GetVariableName(CredentialType type) => type switch
    {
        CredentialType.Drive => "TASKMIND_GOOGLE_DRIVE_CREDENTIALS",
        CredentialType.Translate => "TASKMIND_GOOGLE_TRANSLATE_CREDENTIALS",
        CredentialType.Gmail => "TASKMIND_GOOGLE_GMAIL_CREDENTIALS",
        _ => null
    };
}