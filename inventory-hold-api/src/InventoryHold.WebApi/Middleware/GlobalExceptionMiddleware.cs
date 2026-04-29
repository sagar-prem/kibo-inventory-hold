using System.Text.Json;
using FluentValidation;
using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Exceptions;

namespace InventoryHold.WebApi.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException vex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, new ErrorResponse
            {
                Code = "validation_error",
                Message = "One or more validation errors occurred.",
                Errors = vex.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()),
                TraceId = context.TraceIdentifier
            });
        }
        catch (HoldNotFoundException nf)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, ToError(nf, context));
        }
        catch (HoldAlreadyReleasedException ar)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, ToError(ar, context));
        }
        catch (HoldAlreadyExpiredException ae)
        {
            await WriteAsync(context, StatusCodes.Status410Gone, ToError(ae, context));
        }
        catch (InsufficientStockException isx)
        {
            await WriteAsync(context, StatusCodes.Status422UnprocessableEntity, ToError(isx, context));
        }
        catch (ArgumentException aex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, new ErrorResponse
            {
                Code = "invalid_request",
                Message = aex.Message,
                TraceId = context.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception ({Type})", ex.GetType().Name);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, new ErrorResponse
            {
                Code = "internal_error",
                Message = "An unexpected error occurred.",
                TraceId = context.TraceIdentifier
            });
        }
    }

    private static ErrorResponse ToError(DomainException ex, HttpContext ctx) => new()
    {
        Code = ex.Code,
        Message = ex.Message,
        TraceId = ctx.TraceIdentifier
    };

    private static Task WriteAsync(HttpContext ctx, int statusCode, ErrorResponse body)
    {
        ctx.Response.StatusCode = statusCode;
        ctx.Response.ContentType = "application/json";
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(body, Json));
    }
}
