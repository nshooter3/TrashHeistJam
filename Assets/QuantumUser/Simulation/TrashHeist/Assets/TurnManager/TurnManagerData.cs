using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

using UnityEngine;

using Photon.Deterministic;

using Sirenix.OdinInspector;

namespace Quantum
{
    public class TurnManagerData : AssetObject
    {
        public bool autoProgressStateOnAllPlayersConfirmed;
        
        public TurnHandlingStrategy turnHandlingStrategy;
    }
}
