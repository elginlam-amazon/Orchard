using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Http;
using System.Xml;
using System.Xml.Linq;
using Orchard.Core.XmlRpc.Services;
using Orchard.Mvc.ModelBinders;
using IModelBinderProvider = Orchard.Mvc.ModelBinders.IModelBinderProvider;

namespace Orchard.Core.XmlRpc.Models
{
    public class ModelBinderProvider : IModelBinderProvider, IModelBinder
    {
        private readonly IXmlRpcReader _mapper;

        public ModelBinderProvider(IXmlRpcReader mapper)
        {
            _mapper = mapper;
        }

        public IEnumerable<ModelBinderDescriptor> GetModelBinders()
        {
            return new[] {
                             new ModelBinderDescriptor {
                                                           ModelBinder = this,
                                                           Type = typeof(XRpcMethodCall)
                                                       }
                         };
        }

        public async Task BindModelAsync(ModelBindingContext bindingContext)
        {
            // Ah! xmlrpc is a value provider!!!
            // TODO: refactor this? 
            var request = bindingContext.HttpContext.Request;
            var element = await XElement.LoadAsync(request.Body, LoadOptions.None, bindingContext.HttpContext.RequestAborted);
            bindingContext.Result = ModelBindingResult.Success(_mapper.MapToMethodCall(element));
        }
    }
}