using System;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Orchard.Mvc.ModelBinders
{
    /// <summary>
    /// The application wide model binders published by the shells, keyed by model type.
    /// </summary>
    public class PublishedModelBinders
    {
        public static readonly PublishedModelBinders Instance = new PublishedModelBinders();

        private readonly ConcurrentDictionary<Type, IModelBinder> _binders = new ConcurrentDictionary<Type, IModelBinder>();

        public IModelBinder this[Type type]
        {
            get { return _binders.TryGetValue(type, out var binder) ? binder : null; }
            set { _binders[type] = value; }
        }
    }

    /// <summary>
    /// ASP.NET Core model binder provider returning the binders published by the shells.
    /// </summary>
    public class PublishedModelBinderProvider : Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider
    {
        private readonly PublishedModelBinders _binders;

        public PublishedModelBinderProvider() : this(PublishedModelBinders.Instance)
        {
        }

        public PublishedModelBinderProvider(PublishedModelBinders binders)
        {
            _binders = binders;
        }

        public IModelBinder GetBinder(ModelBinderProviderContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            return _binders[context.Metadata.ModelType];
        }
    }
}
