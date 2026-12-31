using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Dtos;

#region Credential
public enum CredentialType
{
    None = 0,
    Drive = 1,
    Translate = 2,
    Gmail = 3,
}
#endregion

#region Input
public class InputCredential
{
    public CredentialType Type { get; set; }
    public string Path { get; set; }
}
#endregion
