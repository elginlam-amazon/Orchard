using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Orchard.DynamicForms.Services
{
    public interface IController
    {
        TempDataDictionary TempData { get; }
        ModelStateDictionary ModelState { get; }
    }
}