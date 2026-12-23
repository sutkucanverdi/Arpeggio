using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Anything that reacts to the sword without being an enemy.</summary>
    public interface IStrikeable { void OnStruck(SamuraiCatController cat); }
}
