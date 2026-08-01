namespace SimpleTicketSystem.Api.Mcp;

public static class McpResponseHelper
{
    public static object CreateErrorResponse(Exception Ex) => new { error = true, message = Ex.Message };
}
