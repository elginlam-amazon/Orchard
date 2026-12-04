using System;
using System.Configuration;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Glimpse.Core.Extensibility;

using Orchard.Environment.Configuration;
namespace Orchard.Glimpse.GlimpseExtensions
{
    public class WhitelistedIpAddressesSecurityPolicy : IRuntimePolicy
    {
        public RuntimePolicy Execute(IRuntimePolicyContext policyContext)
        {
            var request = HttpContext.Current.Request;
            var whitelistedIpAddressesValue = OrchardConfiguration.GetAppSetting("Orchard.Glimpse:WhitelistedIpAddresses") ?? string.Empty;
            var whitelistedIpAddresses = whitelistedIpAddressesValue.Split(new[] { ";" }, StringSplitOptions.RemoveEmptyEntries);

            if (request.IsLocal() || !whitelistedIpAddresses.Any())
            {
                return RuntimePolicy.On;
            }

            return whitelistedIpAddresses.Contains(request.GetUserHostAddress()) ? RuntimePolicy.On : RuntimePolicy.Off;
        }

        public RuntimeEvent ExecuteOn => RuntimeEvent.EndRequest | RuntimeEvent.ExecuteResource;
    }
}