using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Orchard.Mvc;
namespace Orchard.DisplayManagement
{
    /// <summary>
    /// Used to create a dynamic, contextualized Display object to dispatch shape rendering
    /// </summary>
    public interface IDisplayHelperFactory : IDependency
    {
        dynamic CreateHelper(ViewContext viewContext, IViewDataContainer viewDataContainer);
    }
}