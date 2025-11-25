using System.Collections.Generic;
using System.Linq;

using Quantum;

using UnityEngine;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Profiles.Color;

[CreateAssetMenu(fileName = "THColorPalette", menuName = "Trash Heist/Scriptable Objects/THColorPalette", order = 1)]
public class THColorPalette : ColorThemeProfile
{
    #region Variables

    [field: SerializeField]
    public SerializedDictionary<PlayerRef, SmartColor> PlayerColors { get; private set; }

    #endregion
    #region Unity Methods

    

    #endregion
    #region Core Methods

    public static bool TryGetDefaultTheme(out THColorPalette theme)
    {
        THColorPalette[] allColorProfiles = Resources.LoadAll<THColorPalette>("");

        if (allColorProfiles.Length == 1) //if exactly one, immediately grab it
        {
            theme = allColorProfiles[0];
        }
        else if (allColorProfiles.Length > 0) //if multiple, try and grab the one labeled default. If that fails, just grab first
        {
            IEnumerable<THColorPalette> filter = allColorProfiles.Where(ctp => ctp.name.ToLower().Contains("default"));

            theme = filter.Count() > 0 ? filter.First() : allColorProfiles[0];
        }
        else
        {
            theme = null;
        }

        return theme != null;
    }
    
    public bool TryGetPlayerColor(PlayerRef player, out SmartColor themeSmartColor)
    {
        return PlayerColors.TryGetValue(player, out themeSmartColor);
    }

    #endregion
    #region Helpers

    

    #endregion
}
