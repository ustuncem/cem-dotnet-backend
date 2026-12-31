using CemBackend.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CemBackend.Application.Abstractions.Behaviors;

internal sealed partial class RequestLoggingPipelineBehavior<TRequest, TResponse>(ILogger<TRequest> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        try
        {
            var response = await next(cancellationToken);
            var outcome = response is Result { IsFailure: true } result ? result.Error.Code : "success";
            LogRequest(logger, name, outcome);
            return response;
        }
        catch (Exception exception)
        {
            var failure = exception.GetType().Name;
            LogRequest(logger, name, failure);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Handled {RequestName} with outcome {Outcome}")]
    private static partial void LogRequest(ILogger logger, string requestName, string outcome);
}
