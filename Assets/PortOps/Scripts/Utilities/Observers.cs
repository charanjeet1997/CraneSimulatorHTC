using DataBindingFramework;
using ServiceLocatorFramework;

namespace PortOps
{
    /// <summary>Shortcut for the DataBindingFramework observer lookup.</summary>
    public static class Observers
    {
        public static IObserver<T> Get<T>(string name)
        {
            if (ServiceLocator.Current == null || !ServiceLocator.Current.IsExist(out IObserverManager m)) return null;
            return m.GetOrCreateObserver<T>(name);
        }
    }
}
