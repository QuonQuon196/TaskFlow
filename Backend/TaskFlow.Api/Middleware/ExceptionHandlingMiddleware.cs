using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common;

namespace TaskFlow.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client đã ngắt kết nối
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, title) = ex switch
            {
                AppException app => (app.StatusCode, app.Message),
                // 2601/2627: trùng khóa UNIQUE (hai request đăng ký cùng email)
                DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } }
                    => (StatusCodes.Status409Conflict, "Dữ liệu đã tồn tại."),
                _ => (StatusCodes.Status500InternalServerError, "Lỗi hệ thống, vui lòng thử lại.")
            };

            if (status == StatusCodes.Status500InternalServerError)
                logger.LogError(ex, "Unhandled exception");

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(
                new ProblemDetails { Status = status, Title = title },
                options: null, contentType: "application/problem+json");
        }
    }
}
