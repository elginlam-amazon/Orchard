using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Environment.Extensions.Models;

namespace Orchard.Themes
{
    public interface IThemeManager : IDependency
    {
        ExtensionDescriptor GetRequestTheme(ActionContext requestContext);
    }
}
