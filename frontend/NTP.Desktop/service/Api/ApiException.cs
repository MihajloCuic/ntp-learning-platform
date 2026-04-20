using System;
using System.Net;

namespace NTP.Desktop.service.Api
{
    public class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        public ApiException(HttpStatusCode statusCode, string message)
            : base(message)
        {
            StatusCode = statusCode;
        }

        public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;
        public bool IsForbidden => StatusCode == HttpStatusCode.Forbidden;
        public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
        public bool IsConflict => StatusCode == HttpStatusCode.Conflict;
        public bool IsBadRequest => StatusCode == HttpStatusCode.BadRequest;
    }
}
