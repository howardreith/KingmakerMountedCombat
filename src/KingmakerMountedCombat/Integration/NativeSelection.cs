using Kingmaker;
using Kingmaker.UI._ConsoleUI.Models;
using Kingmaker.UI.Selection;

namespace KingmakerMountedCombat.Integration
{
    // Who is selected, as the game itself asks (UIAccess.SelectionManager). With a pad another manager keeps it, and the mouse's is not even
    // there: whoever read that one alone found nobody selected and told the player to select the rider who already was.
    internal static class NativeSelection
    {
        internal static SelectionManagerBase Current =>
            Game.Instance?.IsControllerGamepad == true ? (SelectionManagerBase)UnitSelectionManager.Instance : SelectionManager.Instance;
    }
}
