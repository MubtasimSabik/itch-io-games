using Environmental;

namespace Switches
{
    /// <summary>Plate that holds a ramp open while something stands on it.</summary>
    public class PressurePlateRamp : PressurePlateBase
    {
        public RampController rampController;

        protected override void OnPressed()
        {
            if (rampController != null) rampController.OpenRamp();
        }

        protected override void OnReleased()
        {
            if (rampController != null) rampController.CloseRamp();
        }
    }
}
