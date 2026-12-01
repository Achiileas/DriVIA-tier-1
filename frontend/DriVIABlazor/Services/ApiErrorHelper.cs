using System.Net;

namespace DriVIABlazor.Services;

public static class ApiErrorHelper
{
    // unauthorizedMessage: optional text for 401, used by login ("Wrong email or password.")
    public static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> request,
        string? unauthorizedMessage = null)
    {
        HttpResponseMessage response;

        try
        {
            response = await request();
        }
        catch (HttpRequestException)
        {
            throw new Exception("Unable to connect to the server. Is Tier 2 running?");
        }
        catch (TaskCanceledException)
        {
            throw new Exception("The request timed out. Please try again.");
        }

        if (!response.IsSuccessStatusCode)
        {
            string message = response.StatusCode == HttpStatusCode.Unauthorized && unauthorizedMessage != null
                ? unauthorizedMessage
                : GetErrorMessage(response.StatusCode);
            response.Dispose();
            throw new Exception(message);
        }

        return response;
    }

    public static string GetErrorMessage(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.BadRequest => "Please check your entered information.",
            HttpStatusCode.Unauthorized => "You are not logged in, or your session has expired. Please log in again.",
            HttpStatusCode.Forbidden => "You do not have permission to perform this action.",
            HttpStatusCode.NotFound => "The requested information could not be found.",
            HttpStatusCode.Conflict => "This conflicts with existing data (for example the car is already booked, or the email is taken).",
            HttpStatusCode.ServiceUnavailable => "The database server (Tier 3) is not available. Please try again later.",
            _ => "Something went wrong. Please try again later."
        };
    }
}