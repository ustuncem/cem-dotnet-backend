using System.Diagnostics;
using CemBackend.Application.Abstractions.Data;
using CemBackend.SharedKernel;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace CemBackend.Api.Extensions;

internal static class ApiErrors
{
    public static ObjectResult ProblemFor(this ControllerBase controller, DomainError error)
    {
        var status = error.Type switch
        {
            ErrorType.NotFound => 404,
            ErrorType.Conflict => 409,
            ErrorType.Validation or ErrorType.Problem => 400,
            _ => 500
        };
        return controller.Problem(statusCode: status, title: ReasonPhrases.GetReasonPhrase(status),
            detail: status == 500 ? null : error.Description,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

    public static void UseApiErrors(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            SuppressDiagnosticsCallback = context => context.Exception is ValidationException
                or ConcurrencyException or BadHttpRequestException,
            ExceptionHandler = context => context.Features.Get<IExceptionHandlerFeature>()?.Error switch
            {
                ValidationException validation => WriteValidationAsync(context, validation),
                ConcurrencyException => WriteAsync(context, 409, "conflict"),
                BadHttpRequestException bad => WriteAsync(context, bad.StatusCode, "invalid_request"),
                _ => WriteAsync(context, 500, "internal_error")
            }
        });

        app.UseStatusCodePages(page =>
        {
            var status = page.HttpContext.Response.StatusCode;
            var code = status switch
            {
                400 => "invalid_request",
                404 => "not_found",
                409 => "conflict",
                _ => "http_error"
            };
            return WriteAsync(page.HttpContext, status, code);
        });
    }

    private static Task WriteValidationAsync(HttpContext context, ValidationException exception)
    {
        var validation = new ValidationError(exception.Errors.Select(failure =>
            DomainError.Validation(failure.PropertyName, failure.ErrorMessage)));
        var extensions = ExtensionsFor(context, validation.Code);
        extensions["errors"] = validation.Errors.GroupBy(error => error.Code)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
        return Results.Problem(statusCode: 400, title: validation.Description, extensions: extensions)
            .ExecuteAsync(context);
    }

    private static Task WriteAsync(HttpContext context, int status, string code) =>
        Results.Problem(statusCode: status, title: ReasonPhrases.GetReasonPhrase(status),
            extensions: ExtensionsFor(context, code)).ExecuteAsync(context);

    private static Dictionary<string, object?> ExtensionsFor(HttpContext context, string code) =>
        new() { ["code"] = code, ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier };
}
