namespace Orbit;

/// <summary>
/// Marker type for the app's UI texts: <c>IStringLocalizer&lt;SharedResource&gt;</c> reads
/// Resources/SharedResource.resx (English) and Resources/SharedResource.sv.resx (Swedish).
/// The class must stay in the root namespace, because the file path is built from it.
/// </summary>
public sealed class SharedResource
{
    public const string ResourcesPath = "Resources";
}
