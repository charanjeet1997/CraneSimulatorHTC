using UnityEngine;

namespace PortOps.Cargo
{
    /// <summary>Container identity, size and carried/placed state. No UI strings, no scoring.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ContainerCargo : MonoBehaviour
    {
        [SerializeField] private string containerId = "ABCU1234567";
        [SerializeField] private int lengthFeet = 40;
        [SerializeField] private float massTonnes = 18f;
        [SerializeField] private BoxCollider box;

        public string ContainerId => containerId;
        public int LengthFeet => lengthFeet;
        public float MassTonnes => massTonnes;
        public bool IsCarried { get; private set; }
        public ContainerSlot Slot { get; private set; }
        public BoxCollider Box => box;

        public float TopY => box.bounds.max.y;
        public float BottomY => box.bounds.min.y;
        public Vector3 TopCenter { get { var b = box.bounds; return new Vector3(b.center.x, b.max.y, b.center.z); } }
        public Vector3 BottomCenter { get { var b = box.bounds; return new Vector3(b.center.x, b.min.y, b.center.z); } }

        private Transform homeParent;

        private void Reset() => box = GetComponent<BoxCollider>();
        private void Awake() { if (!box) box = GetComponent<BoxCollider>(); homeParent = transform.parent; }

        public void Configure(string id, int feet)
        {
            containerId = id;
            lengthFeet = feet;
        }

        public void PlaceIn(ContainerSlot slot)
        {
            Slot = slot;
            slot?.SetOccupant(this);
        }

        /// <summary>Kinematic carry: container rigidly follows the spreader (no PhysX joints on the gantry).</summary>
        public void AttachTo(Transform spreader)
        {
            if (Slot) { Slot.SetOccupant(null); Slot = null; }
            IsCarried = true;
            transform.SetParent(spreader, true);
        }

        public void Release(ContainerSlot slot)
        {
            IsCarried = false;
            transform.SetParent(homeParent, true);
            PlaceIn(slot);
        }
    }
}
