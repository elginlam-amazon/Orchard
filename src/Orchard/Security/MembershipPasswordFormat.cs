namespace Orchard.Security
{
    /// <summary>
    /// The storage format of the user passwords (same values as System.Web.Security.MembershipPasswordFormat).
    /// </summary>
    public enum MembershipPasswordFormat
    {
        Clear = 0,
        Hashed = 1,
        Encrypted = 2
    }
}
