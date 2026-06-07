namespace NuageReport.Plugin.Infrastructure;

internal static class HostAuthority
{
    public static bool IsAuthoritativeHost()
    {
        if (GameManager.instance == null)
        {
            return false;
        }

        return SemiFunc.IsMasterClientOrSingleplayer();
    }
}
