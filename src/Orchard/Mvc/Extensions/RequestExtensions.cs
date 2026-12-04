using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;

namespace Orchard
{
    /// <summary>
    /// Helpers exposing request information in the shape the Orchard code base uses it.
    /// </summary>
    public static class RequestExtensions
    {
        /// <summary>
        /// The absolute URL of the request.
        /// </summary>
        public static Uri GetUri(this HttpRequest request)
        {
            return new Uri(request.GetDisplayUrl());
        }

        /// <summary>
        /// The path and query string of the request, including the application path base.
        /// </summary>
        public static string GetRawUrl(this HttpRequest request)
        {
            return request.PathBase.Add(request.Path).Value + request.QueryString.Value;
        }

        /// <summary>
        /// The path of the request, including the application path base (e.g. "/OrchardLocal/Admin").
        /// </summary>
        public static string GetFullPath(this HttpRequest request)
        {
            return request.PathBase.Add(request.Path).Value ?? "/";
        }

        /// <summary>
        /// The virtual path of the application ("/" when the application is hosted at the root).
        /// </summary>
        public static string GetApplicationPath(this HttpRequest request)
        {
            return request.PathBase.HasValue ? request.PathBase.Value : "/";
        }

        /// <summary>
        /// The application relative path of the request (e.g. "~/Admin").
        /// </summary>
        public static string GetAppRelativePath(this HttpRequest request)
        {
            return "~" + (request.Path.HasValue ? request.Path.Value : "/");
        }

        public static Uri GetUrlReferrer(this HttpRequest request)
        {
            var referer = request.Headers.Referer.ToString();
            return !string.IsNullOrEmpty(referer) && Uri.TryCreate(referer, UriKind.Absolute, out var uri) ? uri : null;
        }

        public static string GetUserAgent(this HttpRequest request)
        {
            return request.Headers.UserAgent.ToString();
        }

        public static string GetUserHostAddress(this HttpRequest request)
        {
            return request.HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        public static bool IsAjaxRequest(this HttpRequest request)
        {
            return string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.Ordinal);
        }

        public static bool IsAuthenticated(this HttpRequest request)
        {
            return request.HttpContext.User?.Identity?.IsAuthenticated == true;
        }

        /// <summary>
        /// Returns true when the request comes from the local machine.
        /// </summary>
        public static bool IsLocal(this HttpRequest request)
        {
            var connection = request.HttpContext.Connection;
            if (connection.RemoteIpAddress == null)
                return true;

            if (connection.LocalIpAddress != null)
                return connection.RemoteIpAddress.Equals(connection.LocalIpAddress) || IPAddress.IsLoopback(connection.RemoteIpAddress);

            return IPAddress.IsLoopback(connection.RemoteIpAddress);
        }

        /// <summary>
        /// Returns the value of an IIS server variable (e.g. REMOTE_ADDR, HTTP_HOST or any HTTP_* request header).
        /// </summary>
        public static string GetServerVariable(this HttpRequest request, string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            switch (name.ToUpperInvariant())
            {
                case "REMOTE_ADDR":
                case "REMOTE_HOST":
                    return request.GetUserHostAddress();
                case "REMOTE_PORT":
                    return request.HttpContext.Connection.RemotePort.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case "LOCAL_ADDR":
                    return request.HttpContext.Connection.LocalIpAddress?.ToString();
                case "SERVER_NAME":
                    return request.Host.Host;
                case "SERVER_PORT":
                    return (request.Host.Port ?? (request.IsHttps ? 443 : 80)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                case "SERVER_PROTOCOL":
                    return request.Protocol;
                case "HTTPS":
                    return request.IsHttps ? "on" : "off";
                case "REQUEST_METHOD":
                    return request.Method;
                case "QUERY_STRING":
                    return request.QueryString.HasValue ? request.QueryString.Value.TrimStart('?') : string.Empty;
                case "URL":
                case "PATH_INFO":
                case "SCRIPT_NAME":
                    return request.GetFullPath();
            }

            if (name.StartsWith("HTTP_", StringComparison.OrdinalIgnoreCase))
            {
                // HTTP_X_FORWARDED_FOR is the X-Forwarded-For header
                var headerName = name.Substring(5).Replace('_', '-');
                var value = request.Headers[headerName].ToString();
                return string.IsNullOrEmpty(value) ? null : value;
            }

            return null;
        }

        /// <summary>
        /// Returns a value from the query string, the form, the cookies or the server variables, like HttpRequest.Params did.
        /// </summary>
        public static string GetParam(this HttpRequest request, string name)
        {
            if (request.Query.TryGetValue(name, out var queryValue))
                return queryValue.ToString();

            if (request.HasFormContentType && request.Form.TryGetValue(name, out var formValue))
                return formValue.ToString();

            if (request.Cookies.TryGetValue(name, out var cookieValue))
                return cookieValue;

            return request.GetServerVariable(name);
        }
    }
}
