using UnityEngine;

namespace Arpeggio
{
    /// <summary>Binary container for the generated valley meshes, so the asset stays small and out of text diffs.</summary>
    [PreferBinarySerialization]
    public class MeshLibrary : ScriptableObject { }
}
