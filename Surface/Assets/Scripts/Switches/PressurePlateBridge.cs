using Environmental;

namespace Switches
{
    /// <summary>Plate that flips a bridge between working and stopped each time it is stepped on.</summary>
    public class PressurePlateBridge : PressurePlateBase
    {
        public BridgeController bridgeController;

        private bool _bridgeIsOpen;

        protected override void OnPressed()
        {
            if (bridgeController == null) return;
            _bridgeIsOpen = !_bridgeIsOpen;
            bridgeController.SetLeverActivated(_bridgeIsOpen);
        }
    }
}
