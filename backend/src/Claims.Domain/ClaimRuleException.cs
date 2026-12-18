namespace Claims.Domain;

/// <summary>A request that breaks a business rule, as opposed to a bug.</summary>
public sealed class ClaimRuleException(string message) : Exception(message);
