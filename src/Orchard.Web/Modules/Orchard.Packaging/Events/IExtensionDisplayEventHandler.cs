using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using Microsoft.AspNetCore.Routing;
using Orchard.Environment.Extensions.Models;
using Orchard.Events;

namespace Orchard.Packaging.Events
{
    public interface IExtensionDisplayEventHandler : IEventHandler
    {
        /// <summary>
        /// Called before an extension is displayed
        /// </summary>
        IEnumerable<string> Displaying(ExtensionDescriptor extensionDescriptor, ActionContext requestContext);
    }
}