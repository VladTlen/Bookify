namespace Bookify.Infrastructure.Authentication.Models;

public sealed class CredentialRepresentationModel
{
	public string Value { get; init; }
	public bool Temporary { get; init; }
	public string Type { get; init; }
}
