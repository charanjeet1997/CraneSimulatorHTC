using System.Collections.Generic;
using PortOps.Cargo;
using PortOps.Models.World;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Managers
{
    /// <summary>
    /// Tracks active TerminalTruck instances in the environment scene and triggers departures.
    /// Resolved via ServiceLocator.Current.
    /// </summary>
    public sealed class TruckManager : MonoBehaviour
    {
        private readonly List<TerminalTruck> trucks = new List<TerminalTruck>();

        private void Awake() => ServiceLocator.Current.Register(this);

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<TruckManager>())
                ServiceLocator.Current.Unregister<TruckManager>();
        }

        public void Register(TerminalTruck truck)
        {
            if (truck && !trucks.Contains(truck)) trucks.Add(truck);
        }

        public void Unregister(TerminalTruck truck)
        {
            if (truck) trucks.Remove(truck);
        }

        public TerminalTruck FindTruckForSlot(string slotId, Vector3 slotPosition)
        {
            foreach (var t in trucks)
            {
                if (t != null && t.LaneSlotId == slotId) return t;
            }
            foreach (var t in trucks)
            {
                if (t != null && Mathf.Abs(t.transform.position.x - slotPosition.x) < 1.5f) return t;
            }
            return null;
        }

        public void Depart(string slotId, Vector3 slotPos, ContainerCargo cargo)
        {
            var truck = FindTruckForSlot(slotId, slotPos);
            truck?.Depart(cargo);
        }
    }
}
