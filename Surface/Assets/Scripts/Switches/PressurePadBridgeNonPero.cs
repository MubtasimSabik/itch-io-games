using Environmental;

namespace Switches
{
    /// <summary>One-shot plate that lowers a drawbridge for good.</summary>
    public class PressurePadBridgeNonPero : PressurePlateBase
    {
        public BridgeControllerNonPero bridgeController;

        protected override bool OneShot => true;

        protected override void OnPressed()
        {
            if (bridgeController != null) bridgeController.SetLeverActivated();
        }
    }
}
