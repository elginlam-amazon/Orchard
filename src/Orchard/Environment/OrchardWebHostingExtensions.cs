using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Primitives;
using Orchard.Mvc;
using Orchard.Mvc.DataAnnotations;
using Orchard.Mvc.Filters;
using Orchard.Mvc.ModelBinders;
using Orchard.Mvc.Routes;
using Orchard.Mvc.ViewEngines.ThemeAwareness;
using Orchard.Security.Providers;

namespace Orchard.Environment
{
    /// <summary>
    /// Integration of Orchard with the ASP.NET Core MVC services and request pipeline.
    /// </summary>
    public static class OrchardWebHostingExtensions
    {
        /// <summary>
        /// Registers the MVC services used by Orchard: controllers activated from the shell containers,
        /// the shell filters, view engines, model binders and validators, the authentication cookie and the anti-forgery service.
        /// </summary>
        public static IMvcBuilder AddOrchardMvc(this IServiceCollection services, string contentRootPath)
        {
            if (string.IsNullOrEmpty(contentRootPath))
                throw new ArgumentNullException(nameof(contentRootPath));

            services.AddHttpContextAccessor();
            services.AddMemoryCache();
            services.AddDistributedMemoryCache();
            services.AddSession();

            services.AddSingleton<IControllerActivator, OrchardControllerFactory>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<Microsoft.AspNetCore.Mvc.Filters.IFilterProvider, OrchardFilterProvider>());
            services.AddSingleton<OrchardActionDescriptorChangeProvider>();
            services.AddSingleton<IActionDescriptorChangeProvider>(sp => sp.GetRequiredService<OrchardActionDescriptorChangeProvider>());

            services.AddAntiforgery(options =>
            {
                options.FormFieldName = "__RequestVerificationToken";
            });

            services
                .AddAuthentication(FormsAuthenticationService.AuthenticationScheme)
                .AddCookie(FormsAuthenticationService.AuthenticationScheme, options =>
                {
                    options.Cookie.Name = ".ASPXAUTH";
                    options.Cookie.HttpOnly = true;
                    options.LoginPath = "/Users/Account/AccessDenied";
                    options.AccessDeniedPath = "/Users/Account/AccessDenied";
                    options.SlidingExpiration = true;
                    options.Events = new CookieAuthenticationEvents
                    {
                        // The path of the cookie depends on the tenant (see FormsAuthenticationService).
                        OnSigningIn = context =>
                        {
                            ApplyCookieOptions(context.Properties, context.CookieOptions);
                            return System.Threading.Tasks.Task.CompletedTask;
                        },
                        OnSigningOut = context =>
                        {
                            ApplyCookieOptions(context.Properties, context.CookieOptions);
                            return System.Threading.Tasks.Task.CompletedTask;
                        }
                    };
                });

            var mvcBuilder = services
                .AddControllersWithViews(options =>
                {
                    // Orchard routes are published at runtime by the shells, as routers.
                    options.EnableEndpointRouting = false;
                    options.ModelBinderProviders.Insert(0, new PublishedModelBinderProvider());
                    options.ModelValidatorProviders.Insert(0, new LocalizedModelValidatorProvider());
                    options.Conventions.Add(new OrchardControllerAreaConvention());
                })
#pragma warning disable ASPDEPR003 // Module and theme views are compiled when they are used, from the files of the web application.
                .AddRazorRuntimeCompilation(options =>
                {
                    options.FileProviders.Clear();
                    options.FileProviders.Add(new PhysicalFileProvider(contentRootPath));
                })
#pragma warning restore ASPDEPR003
                .AddSessionStateTempDataProvider();

            services.Configure<Microsoft.AspNetCore.Mvc.Razor.RazorViewEngineOptions>(options =>
            {
                // Views are located by the theme aware view engine of the shells.
                options.ViewLocationFormats.Clear();
                options.AreaViewLocationFormats.Clear();
                options.PageViewLocationFormats.Clear();
                options.AreaPageViewLocationFormats.Clear();
            });

            services.Configure<MvcViewOptions>(options =>
            {
                options.ViewEngines.Insert(0, new ThemeAwareViewEngineShim());
            });

            return mvcBuilder;
        }

        /// <summary>
        /// Initializes the Orchard hosting environment and adds the routes published by the shells to the request pipeline.
        /// </summary>
        public static IApplicationBuilder UseOrchardRoutes(this IApplicationBuilder app, OrchardRouteCollection routeCollection)
        {
            if (routeCollection == null)
                throw new ArgumentNullException(nameof(routeCollection));

            OrchardRouting.ConstraintResolver = app.ApplicationServices.GetRequiredService<IInlineConstraintResolver>();

            app.UseMvc(routes =>
            {
                OrchardRouting.DefaultHandler = routes.DefaultHandler;
                routes.Routes.Add(routeCollection);
            });

            return app;
        }

        /// <summary>
        /// Initializes the paths of the Orchard hosting environment from the ASP.NET Core host.
        /// </summary>
        public static void InitializeOrchardHostingEnvironment(this IApplicationBuilder app)
        {
            var environment = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
            var lifetime = app.ApplicationServices.GetRequiredService<IHostApplicationLifetime>();
            OrchardHostingEnvironment.Initialize(environment.ContentRootPath, lifetime.StopApplication);
        }

        /// <summary>
        /// Makes the controllers and views of the extension assemblies loaded by Orchard available to MVC.
        /// </summary>
        public static void RegisterOrchardExtensionAssemblies(this IApplicationBuilder app)
        {
            var partManager = app.ApplicationServices.GetRequiredService<ApplicationPartManager>();
            var changeProvider = app.ApplicationServices.GetRequiredService<OrchardActionDescriptorChangeProvider>();
            var frameworkAssemblyName = typeof(IDependency).Assembly.GetName().Name;

            void AddAssembly(Assembly assembly)
            {
                if (assembly.IsDynamic)
                    return;

                var referencesFramework = assembly.GetName().Name == frameworkAssemblyName
                    || assembly.GetReferencedAssemblies().Any(name => name.Name == frameworkAssemblyName);
                if (!referencesFramework)
                    return;

                lock (partManager)
                {
                    if (partManager.ApplicationParts.OfType<AssemblyPart>().Any(part => part.Assembly == assembly))
                        return;

                    partManager.ApplicationParts.Add(new AssemblyPart(assembly));
                }

                changeProvider.SignalChange();
            }

            AppDomain.CurrentDomain.AssemblyLoad += (sender, args) => AddAssembly(args.LoadedAssembly);
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                AddAssembly(assembly);
            }
        }

        private static void ApplyCookieOptions(Microsoft.AspNetCore.Authentication.AuthenticationProperties properties, Microsoft.AspNetCore.Http.CookieOptions cookieOptions)
        {
            if (properties == null)
                return;

            if (properties.Items.TryGetValue(FormsAuthenticationService.CookiePathItemKey, out var path) && !string.IsNullOrEmpty(path))
                cookieOptions.Path = path;

            if (properties.Items.TryGetValue(FormsAuthenticationService.CookieRequiresSslItemKey, out var requiresSsl) && requiresSsl == "true")
                cookieOptions.Secure = true;
        }
    }

    /// <summary>
    /// Notifies MVC that the controllers changed when extension assemblies are loaded.
    /// </summary>
    public class OrchardActionDescriptorChangeProvider : IActionDescriptorChangeProvider
    {
        private CancellationTokenSource _tokenSource = new CancellationTokenSource();

        public IChangeToken GetChangeToken()
        {
            return new CancellationChangeToken(_tokenSource.Token);
        }

        public void SignalChange()
        {
            var previous = Interlocked.Exchange(ref _tokenSource, new CancellationTokenSource());
            previous.Cancel();
        }
    }

    /// <summary>
    /// Associates the controllers with the area of their extension: the module name, or the name of the
    /// core module (e.g. "Contents" for Orchard.Core.Contents.Controllers).
    /// </summary>
    public class OrchardControllerAreaConvention : IControllerModelConvention
    {
        private const string CoreNamespacePrefix = "Orchard.Core.";

        public void Apply(ControllerModel controller)
        {
            if (controller.RouteValues.ContainsKey("area"))
                return;

            var controllerType = controller.ControllerType;
            var assemblyName = controllerType.Assembly.GetName().Name;
            string area;

            if (assemblyName == "Orchard.Core" && controllerType.Namespace != null && controllerType.Namespace.StartsWith(CoreNamespacePrefix))
            {
                area = controllerType.Namespace.Substring(CoreNamespacePrefix.Length).Split('.')[0];
            }
            else
            {
                area = assemblyName;
            }

            controller.RouteValues["area"] = area;
        }
    }
}
