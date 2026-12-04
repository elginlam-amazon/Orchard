using System;
using System.Collections.Generic;
using System.Linq;
using Orchard.DisplayManagement.Descriptors.ShapeTemplateStrategy;

namespace Orchard.Mvc.ViewEngines.Razor
{
    /// <summary>
    /// Declares the Razor view files (.cshtml) as shape templates.
    /// </summary>
    public class RazorViewEngineProvider : IShapeTemplateViewEngine
    {
        public IEnumerable<string> DetectTemplateFileNames(IEnumerable<string> fileNames)
        {
            return fileNames.Where(fileName => fileName.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase));
        }
    }
}
