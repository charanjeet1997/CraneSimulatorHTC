using PortOps.Controllers;
using ServiceLocatorFramework;

namespace PortOps.UI
{
    /// <summary>The running session. It has no panel of its own: the cabin displays belong to the crane.</summary>
    public sealed class TrainingScreen : UISystem.Screen
    {
        public override void Show()
        {
            ServiceLocator.Current.Get<SessionFlowController>().SetPaused(false);
            base.Show();
        }
    }
}
