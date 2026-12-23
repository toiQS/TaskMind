using System.Text;
using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Oaths;

namespace TaskMind.ApplicationLayer.Features.Oauths
{
    public class ReadCredentialCommand(List<InputCredential> credentials) : IRequest<ServiceResult>
    {
        public List<InputCredential> Credentials { get; } = credentials;
    }

    public class ReadCredentialCommandHandler : IRequestHandler<ReadCredentialCommand, ServiceResult>
    {
        public async Task<ServiceResult> Handle(ReadCredentialCommand request, CancellationToken cancellationToken)
        {
            var loaded = new Dictionary<string, string>();

            foreach (var credential in request.Credentials)
            {
                var name = GetVariableName(credential.Type);
                loaded[name] = await File.ReadAllTextAsync(credential.Path, Encoding.UTF8, cancellationToken);
            }

            // Set only after every file was read, to avoid a half-updated state
            foreach (var (name, value) in loaded)
            {
                Environment.SetEnvironmentVariable(name, value); // overwrites any old value
            }

            return ServiceResult.Success();
        }

        private static string GetVariableName(CredentialType type) => type switch
        {
            CredentialType.Drive => "TASKMIND_GOOGLE_DRIVE_CREDENTIALS",
            CredentialType.Translate => "TASKMIND_GOOGLE_TRANSLATE_CREDENTIALS",
            CredentialType.Gmail => "TASKMIND_GOOGLE_GMAIL_CREDENTIALS",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported credential type")
        };
    }
}