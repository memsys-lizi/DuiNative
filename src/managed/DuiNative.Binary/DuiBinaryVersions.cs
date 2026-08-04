namespace DuiNative.Binary;

/// <summary>
/// Stable compatibility numbers written into every compiled DuiNative view.
/// These numbers change only when an older host can no longer read or execute
/// the corresponding data safely.
/// </summary>
public static class DuiBinaryVersions
{
    public const ushort Format = 1;
    public const ushort RuntimeApi = 1;
    public const ushort ComponentApi = 1;
}
