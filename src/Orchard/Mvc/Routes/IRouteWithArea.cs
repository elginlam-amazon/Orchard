namespace Orchard.Mvc.Routes
{
    /// <summary>
    /// A route that is associated with an area (an Orchard extension).
    /// </summary>
    public interface IRouteWithArea
    {
        string Area { get; }
    }
}
