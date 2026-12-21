namespace Artemis.Plugins.Colorful.Ajazz;

/// <summary>
/// Minimal feature-report channel used by <see cref="AjazzAk820Transport"/>.
/// The production implementation wraps HidSharp's <c>HidStream</c>; tests use
/// an in-memory fake to verify the protocol byte for byte.
/// </summary>
internal interface IFeatureReportChannel : IDisposable
{
    void SetFeature(byte[] buffer);
    void GetFeature(byte[] buffer);
}
