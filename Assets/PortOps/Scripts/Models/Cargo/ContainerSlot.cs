using UnityEngine;

namespace PortOps.Cargo
{
    public enum SlotKind { VesselBay, TruckBed, YardGround, YardStack }

    /// <summary>A place a container can rest. Transform position = centre of the support surface, forward = container length axis.</summary>
    public sealed class ContainerSlot : MonoBehaviour
    {
        [SerializeField] private string slotId = "TRUCK LANE 2";
        [SerializeField] private SlotKind kind = SlotKind.TruckBed;
        [SerializeField] private int acceptsFeet = 40;
        [SerializeField] private bool ready = true;  // e.g. truck in position

        public string SlotId => slotId;
        public SlotKind Kind => kind;
        public int AcceptsFeet => acceptsFeet;
        public bool Ready => ready;
        public ContainerCargo Occupant { get; private set; }
        public bool Occupied => Occupant;
        public Vector3 SurfaceCenter => transform.position;

        public void Configure(string id, SlotKind slotKind, int feet)
        {
            slotId = id;
            kind = slotKind;
            acceptsFeet = feet;
        }

        public void SetReady(bool value) => ready = value;
        public void SetOccupant(ContainerCargo cargo) => Occupant = cargo;

        private void OnDrawGizmos()
        {
            Gizmos.color = Occupied ? Color.gray : (ready ? Color.green : new Color(1f, 0.6f, 0f));
            Gizmos.matrix = transform.localToWorldMatrix;
            float len = acceptsFeet >= 40 ? 12.19f : 6.06f;
            Gizmos.DrawWireCube(new Vector3(0, 0.05f, 0), new Vector3(2.44f, 0.1f, len));
        }
    }
}
