namespace Orchard.WebApi.Filters
{
    /// <summary>
    /// Any implementation of <see cref="IApiFilterProvider"/> that is also an ASP.NET Core filter is applied to every action.
    /// </summary>
    public interface IApiFilterProvider : IDependency
    {

    }
}