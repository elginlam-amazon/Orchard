using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Orchard.WarmupStarter
{
    /// <summary>
    /// Holds the incoming requests while the application is warming up, except the requests
    /// that can be served from a warmup copy or from a static file.
    /// </summary>
    public class WarmupMiddleware
    {
        private static readonly object _synLock = new object();
        private static TaskCompletionSource<bool> _warmup;

        private readonly RequestDelegate _next;
        private readonly IWebHostEnvironment _environment;

        public WarmupMiddleware(RequestDelegate next, IWebHostEnvironment environment)
        {
            _next = next;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var warmup = CurrentWarmup();

            // host is available, process every requests
            if (warmup != null)
            {
                // the warmup copy of the page is served
                if (await WarmupUtility.TryServeWarmupCopy(context, _environment))
                    return;

                // static files are processed, other requests take the "on hold" execution path
                if (!WarmupUtility.IsStaticFile(context, _environment))
                    await warmup.Task;
            }

            await _next(context);
        }

        private static TaskCompletionSource<bool> CurrentWarmup()
        {
            lock (_synLock)
            {
                return _warmup;
            }
        }

        /// <summary>
        /// Warmup code is about to start: Any new incoming request is queued 
        /// until "SignalWarmupDone" is called.
        /// </summary>
        public static void SignalWarmupStart()
        {
            lock (_synLock)
            {
                if (_warmup == null)
                {
                    _warmup = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                }
            }
        }

        /// <summary>
        /// Warmup code just completed: All pending requests are processed, 
        /// and any new incoming request is now processed immediately.
        /// </summary>
        public static void SignalWarmupDone()
        {
            TaskCompletionSource<bool> temp;

            lock (_synLock)
            {
                temp = _warmup;
                _warmup = null;
            }

            temp?.TrySetResult(true);
        }
    }
}
