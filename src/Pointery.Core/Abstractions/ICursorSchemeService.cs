using Pointery.Core.Models;

namespace Pointery.Core.Abstractions;

/// <summary>Read / apply the live Windows cursor scheme.</summary>
public interface ICursorSchemeService
{
    CursorScheme SnapshotCurrent(string name = "Current setup");
    void Apply(CursorScheme scheme);
}
