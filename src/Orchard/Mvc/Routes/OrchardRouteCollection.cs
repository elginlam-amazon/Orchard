using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Routing;

namespace Orchard.Mvc.Routes
{
    /// <summary>
    /// The application wide collection of routes published by the running shells.
    /// It is registered in the ASP.NET Core route builder and can be updated while the application is running.
    /// </summary>
    public class OrchardRouteCollection : IRouter
    {
        private readonly ReaderWriterLockSlim _lock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);
        private readonly List<IRouter> _routes = new List<IRouter>();

        public IReadOnlyList<IRouter> Routes
        {
            get
            {
                _lock.EnterReadLock();
                try
                {
                    return _routes.ToArray();
                }
                finally
                {
                    _lock.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Executes an update of the collection while holding the write lock.
        /// </summary>
        public void Update(Action<IList<IRouter>> update)
        {
            _lock.EnterWriteLock();
            try
            {
                update(_routes);
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public async Task RouteAsync(RouteContext context)
        {
            foreach (var route in Routes)
            {
                var snapshot = context.RouteData.PushState(route, null, null);
                try
                {
                    await route.RouteAsync(context);
                    if (context.Handler != null)
                        return;
                }
                finally
                {
                    if (context.Handler == null)
                        snapshot.Restore();
                }
            }
        }

        public VirtualPathData GetVirtualPath(VirtualPathContext context)
        {
            var routes = Routes;

            if (!string.IsNullOrEmpty(context.RouteName))
            {
                foreach (var namedRoute in routes.OfType<HubRoute>().Where(r => string.Equals(r.Name, context.RouteName, StringComparison.OrdinalIgnoreCase)))
                {
                    var namedPath = namedRoute.GetVirtualPath(new VirtualPathContext(context.HttpContext, context.AmbientValues, context.Values));
                    if (namedPath != null)
                        return namedPath;
                }
                return null;
            }

            foreach (var route in routes)
            {
                var virtualPathData = route.GetVirtualPath(context);
                if (virtualPathData != null)
                    return virtualPathData;
            }

            return null;
        }
    }
}
