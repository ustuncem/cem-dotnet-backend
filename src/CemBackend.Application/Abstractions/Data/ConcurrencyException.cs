namespace CemBackend.Application.Abstractions.Data;

public sealed class ConcurrencyException(Exception innerException)
    : Exception("The record changed during the request. Reload it and try again.", innerException);
