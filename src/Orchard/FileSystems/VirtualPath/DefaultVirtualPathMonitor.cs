using System;
using System.Collections.Generic;
using Microsoft.Extensions.Primitives;
using Orchard.Environment;
using Orchard.Caching;
using Orchard.Logging;
using Orchard.Services;

namespace Orchard.FileSystems.VirtualPath
{

    public class DefaultVirtualPathMonitor : IVirtualPathMonitor
    {
        private readonly Thunk _thunk;
        private readonly string _prefix = Guid.NewGuid().ToString("n");
        private readonly IDictionary<string, Weak<Token>> _tokens = new Dictionary<string, Weak<Token>>();
        private readonly IDictionary<string, IDisposable> _watchers = new Dictionary<string, IDisposable>();
        private readonly IClock _clock;

        public DefaultVirtualPathMonitor(IClock clock)
        {
            _clock = clock;
            _thunk = new Thunk(this);
            Logger = NullLogger.Instance;
        }

        public ILogger Logger { get; set; }

        public IVolatileToken WhenPathChanges(string virtualPath)
        {
            var token = BindToken(virtualPath);
            try
            {
                BindSignal(virtualPath);
            }
            catch (Exception e) when (e is ArgumentException || e is System.IO.IOException || e is InvalidOperationException)
            {
                // This exception happens if trying to monitor a directory or file
                // inside a directory which doesn't exist
                Logger.Information(e, "Error monitoring file changes on virtual path '{0}'", virtualPath);

                //TODO: Return a token monitoring first existing parent directory.
            }
            return token;
        }

        private Token BindToken(string virtualPath)
        {
            lock (_tokens)
            {
                Weak<Token> weak;
                if (!_tokens.TryGetValue(virtualPath, out weak))
                {
                    weak = new Weak<Token>(new Token(virtualPath));
                    _tokens[virtualPath] = weak;
                }

                var token = weak.Target;
                if (token == null)
                {
                    token = new Token(virtualPath);
                    weak.Target = token;
                }

                return token;
            }
        }

        private Token DetachToken(string virtualPath)
        {
            lock (_tokens)
            {
                Weak<Token> weak;
                if (!_tokens.TryGetValue(virtualPath, out weak))
                {
                    return null;
                }
                var token = weak.Target;
                weak.Target = null;
                return token;
            }
        }

        private void BindSignal(string virtualPath)
        {
            BindSignal(virtualPath, _thunk.Signal);

        }

        private void BindSignal(string virtualPath, Action<string, object, string> callback)
        {
            string key = _prefix + virtualPath;

            var fileProvider = OrchardHostingEnvironment.FileProvider;
            if (fileProvider == null)
                return;

            lock (_watchers)
            {
                //PERF: Don't watch again if already watched.
                if (_watchers.ContainsKey(key))
                    return;

                var relativePath = OrchardHostingEnvironment.ToRelativePath(virtualPath).TrimEnd('/');
                var physicalPath = OrchardHostingEnvironment.MapPath(virtualPath);
                // Directories are monitored with their content (like ASP.NET cache dependencies did).
                var filter = physicalPath != null && System.IO.Directory.Exists(physicalPath) ? relativePath + "/**/*" : relativePath;
                var changeToken = fileProvider.Watch(filter);

                Logger.Debug("Monitoring virtual path \"{0}\"", virtualPath);

                _watchers[key] = changeToken.RegisterChangeCallback(state =>
                {
                    lock (_watchers)
                    {
                        if (_watchers.TryGetValue(key, out var registration))
                        {
                            _watchers.Remove(key);
                            registration.Dispose();
                        }
                    }
                    callback(key, state, "DependencyChanged");
                }, virtualPath);
            }
        }

        public void Signal(string key, object value, string reason)
        {
            var virtualPath = Convert.ToString(value);
            Logger.Debug("Virtual path changed ({1}) '{0}'", virtualPath, reason);

            var token = DetachToken(virtualPath);
            if (token != null)
                token.IsCurrent = false;
        }

        public class Token : IVolatileToken
        {
            public Token(string virtualPath)
            {
                IsCurrent = true;
                VirtualPath = virtualPath;
            }
            public bool IsCurrent { get; set; }
            public string VirtualPath { get; private set; }

            public override string ToString()
            {
                return string.Format("IsCurrent: {0}, VirtualPath: \"{1}\"", IsCurrent, VirtualPath);
            }
        }

        class Thunk
        {
            private readonly Weak<DefaultVirtualPathMonitor> _weak;

            public Thunk(DefaultVirtualPathMonitor provider)
            {
                _weak = new Weak<DefaultVirtualPathMonitor>(provider);
            }

            public void Signal(string key, object value, string reason)
            {
                var provider = _weak.Target;
                if (provider != null)
                    provider.Signal(key, value, reason);
            }
        }
    }
}