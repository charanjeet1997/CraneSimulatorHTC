using System.Collections;
using PortOps.Cargo;
using PortOps.Managers;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Models.World
{
    /// <summary>
    /// Attached to TerminalTruck game objects in the environment.
    /// Smoothly drives forward along -Z when carrying a loaded container after spreader hoists clear.
    /// </summary>
    public sealed class TerminalTruck : MonoBehaviour
    {
        [SerializeField] private string laneSlotId = "TRUCK LANE 2";
        [SerializeField] private float driveSpeed = 8.0f;
        [SerializeField] private float driveDistance = 90.0f;
        [SerializeField] private float acceleration = 3.0f;

        private Vector3 startPos;
        private bool isDeparting;
        private bool registered;
        private ContainerCargo carriedCargo;

        public string LaneSlotId => laneSlotId;
        public void ConfigureLane(string slotId) => laneSlotId = slotId;

        private void Start()
        {
            startPos = transform.position;
            TryRegister();
        }

        private void Update()
        {
            if (!registered) TryRegister();
        }

        private void TryRegister()
        {
            if (registered) return;
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out TruckManager tm))
            {
                tm.Register(this);
                registered = true;
            }
        }

        private void OnDestroy()
        {
            if (registered && ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out TruckManager tm))
            {
                tm.Unregister(this);
            }
        }

        public void Depart(ContainerCargo cargo)
        {
            if (isDeparting) return;
            carriedCargo = cargo;
            StartCoroutine(DepartRoutine());
        }

        private IEnumerator DepartRoutine()
        {
            isDeparting = true;
            if (carriedCargo != null)
            {
                carriedCargo.transform.SetParent(transform, true);
            }

            float currentSpeed = 0f;
            float traveled = 0f;
            Vector3 moveDir = Vector3.back; // Front of truck faces -Z down the road lane

            while (traveled < driveDistance)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, driveSpeed, acceleration * Time.deltaTime);
                float step = currentSpeed * Time.deltaTime;
                transform.position += moveDir * step;
                traveled += step;
                yield return null;
            }
        }
    }
}
