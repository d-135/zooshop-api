using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ZooShop.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = MapException(exception);

        httpContext.Response.StatusCode = statusCode;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception ex)
    {
        var mysqlEx = FindMySqlException(ex);

        if (mysqlEx is not null)
        {
            // Код 1062 в MySQL — нарушение уникального индекса (Duplicate entry)
            if (mysqlEx.Number == 1062 || mysqlEx.Message.Contains("Duplicate entry", StringComparison.OrdinalIgnoreCase))
            {
                return (
                    StatusCodes.Status409Conflict,
                    "Конфликт уникальности данных",
                    "Запись с такими уникальными значениями уже существует в базе данных."
                );
            }

            // Коды 1042, 0 — невозможно подключиться к серверу MySQL
            if (mysqlEx.Number is 1042 or 0 || mysqlEx.Message.Contains("Unable to connect", StringComparison.OrdinalIgnoreCase))
            {
                return (
                    StatusCodes.Status503ServiceUnavailable,
                    "База данных временно недоступна",
                    "Не удалось установить соединение с сервером базы данных. Повторите попытку позже."
                );
            }
        }

        if (ex is InvalidOperationException && ex.Message.Contains("connect", StringComparison.OrdinalIgnoreCase))
        {
            return (
                StatusCodes.Status503ServiceUnavailable,
                "База данных временно недоступна",
                "Сервис временно не может подключиться к базе данных."
            );
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Внутренняя ошибка сервера",
            "При обработке запроса произошла непредвиденная ошибка."
        );
    }

    private static MySqlException? FindMySqlException(Exception? ex)
    {
        while (ex is not null)
        {
            if (ex is MySqlException mysqlEx)
                return mysqlEx;
            ex = ex.InnerException;
        }
        return null;
    }
}
