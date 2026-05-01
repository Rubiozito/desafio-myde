namespace desafioMyde.Common.Exceptions;

/// <summary>
/// Thrown when a duplicate item is detected (maps to HTTP 400 Bad Request).
/// Example: duplicate CPF within the same tenant.
/// </summary>
public class DuplicatedItemException(string message) : Exception(message);

/// <summary>
/// Thrown when a business rule is violated (maps to HTTP 400 Bad Request).
/// Example: submitting a proposal that is not in the "Simulated" status.
/// </summary>
public class BusinessRuleException(string message) : Exception(message);

/// <summary>
/// Thrown when a requested resource is not found (maps to HTTP 404 Not Found).
/// </summary>
public class NotFoundException(string message) : Exception(message);

