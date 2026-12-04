using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Orchard.Mvc
{
    /// <summary>
    /// An object holding view data, like a view page or a shape rendering context.
    /// </summary>
    public interface IViewDataContainer
    {
        ViewDataDictionary ViewData { get; set; }
    }
}
