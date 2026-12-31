using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Web.Controllers;

public sealed class PulseExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch { UnauthorizedAccessException => 403, KeyNotFoundException => 404, ArgumentException => 400,
            InvalidOperationException => 409, DbUpdateException => 409, _ => 0 };
        if (status == 0) return;
        var title = status switch { 403 => "Pulse permission required.", 404 => "Pulse content not found.", 400 => "Invalid Pulse content or answer.", _ => "Pulse changed or this action is not available. Refresh and try again." };
        context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = title }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
