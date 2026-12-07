namespace ErpAuthorization.Application.Common.Exceptions;

/// <summary>
/// Base class for expected business errors.
/// The API turns every subclass into an HTTP status code with a <c>{ "message": "..." }</c> body,
/// so the message must be safe to show to the user.
/// </summary>
public abstract class AppException(string message) : Exception(message);

/// <summary>HTTP 400 - the request is invalid.</summary>
public sealed class ValidationException(string message) : AppException(message);

/// <summary>HTTP 403 - the caller is not allowed to do this.</summary>
public sealed class ForbiddenException(string message) : AppException(message);

/// <summary>HTTP 404 - the requested item does not exist.</summary>
public sealed class NotFoundException(string message) : AppException(message);

/// <summary>HTTP 409 - the request conflicts with existing data (e.g. duplicate code).</summary>
public sealed class ConflictException(string message) : AppException(message);
