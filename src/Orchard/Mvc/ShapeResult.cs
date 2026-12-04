using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Orchard.Mvc
{
    public class ShapeResult : ViewResult
    {
        public ShapeResult(object controller, dynamic shape)
        {
            ViewData = ShapeResultViewData.From(controller);
            TempData = (controller as Controller)?.TempData;
            ViewData.Model = shape;
            ViewName = "ShapeResult/Display";
        }
    }

    public class ShapePartialResult : PartialViewResult
    {
        public ShapePartialResult(object controller, dynamic shape)
        {
            ViewData = ShapeResultViewData.From(controller);
            TempData = (controller as Controller)?.TempData;
            ViewData.Model = shape;
            ViewName = "ShapeResult/DisplayPartial";
        }
    }

    internal static class ShapeResultViewData
    {
        /// <summary>
        /// The view data of the controller, or new view data when the controller has no view support.
        /// </summary>
        public static ViewDataDictionary From(object controller)
        {
            var viewData = (controller as Controller)?.ViewData;
            if (viewData != null)
                return viewData;

            var modelState = (controller as ControllerBase)?.ModelState ?? new ModelStateDictionary();
            return new ViewDataDictionary(new EmptyModelMetadataProvider(), modelState);
        }
    }
}
