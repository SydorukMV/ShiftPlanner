namespace ShiftPlanner.Api.Services;

public sealed class NotFoundException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

public sealed class BusinessRuleException(string message) : Exception(message);

public sealed class ForbiddenAccessException(string message) : Exception(message);
