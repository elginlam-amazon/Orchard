using System.Collections.Generic;

namespace Orchard.Mvc.ModelBinders
{
    public class ModelBinderPublisher : IModelBinderPublisher
    {
        private readonly PublishedModelBinders _binders;

        public ModelBinderPublisher(PublishedModelBinders binders)
        {
            _binders = binders;
        }

        public void Publish(IEnumerable<ModelBinderDescriptor> binders)
        {
            // MultiTenancy: should hook default model binder instead and rely on shell-specific binders (instead adding to type dictionary)
            foreach (var descriptor in binders)
            {
                _binders[descriptor.Type] = descriptor.ModelBinder;
            }
        }
    }
}
