using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Text.Json;

public class GlobalBadRequestFilter : IResultFilter
{
    private readonly ITempDataDictionaryFactory _tempDataFactory;

    public GlobalBadRequestFilter(
        ITempDataDictionaryFactory tempDataFactory)
    {
        _tempDataFactory = tempDataFactory;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        // Identify BadRequest response
        int? statusCode = context.Result switch
        {
            ObjectResult result => result.StatusCode,
            StatusCodeResult result => result.StatusCode,
            JsonResult result => result.StatusCode,
            _ => null
        };

        // Handle only HTTP 400
        if (statusCode != 400)
            return;

        var request = context.HttpContext.Request;

        // Identify AJAX request
        bool isAjax = string.Equals(
            request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

        bool isBrowser = request.Headers["Accept"].ToString()
            .Contains("text/html", StringComparison.OrdinalIgnoreCase);

        bool isApi = context.ActionDescriptor.EndpointMetadata
            .OfType<ApiControllerAttribute>().Any();

        // Preserve AJAX and API responses
        if (isAjax || isApi || !isBrowser)
            return;

        string message = "Invalid request. Please try again.";

        // Extract response data
        var response = context.Result switch
        {
            ObjectResult result => result.Value,
            JsonResult result => result.Value,
            _ => null
        };

        // Extract message from BadRequest
        if (response != null)
        {
            if (response is string text)
            {
                message = text;
            }
            else
            {
                var json = JsonSerializer.SerializeToElement(response);

                if (json.ValueKind == JsonValueKind.Object &&
                    json.TryGetProperty("message", out var msg) &&
                    msg.ValueKind == JsonValueKind.String)
                {
                    message = msg.GetString() ?? message;
                }
            }
        }

        // Set existing centralized SweetAlert message
        var tempData = _tempDataFactory.GetTempData(
            context.HttpContext);

        tempData["FailureMessage"] = message;

        // Save TempData
        tempData.Save();

        // NEW: Get the previously opened page URL
        string referer = request.Headers["Referer"].ToString();

        // NEW: Validate URL to prevent open redirect attacks
        if (Uri.TryCreate(referer, UriKind.Absolute, out var previousUrl) &&
            string.Equals(previousUrl.Authority,
                request.Host.Value, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(previousUrl.Scheme,
                request.Scheme, StringComparison.OrdinalIgnoreCase))
        {
            // Redirect to the previously opened page
            context.Result = new LocalRedirectResult(
                previousUrl.PathAndQuery);
        }
        else
        {
            // Fallback if previous page is unavailable
            context.Result = new RedirectToActionResult(
                "Index", "Home", null);
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}