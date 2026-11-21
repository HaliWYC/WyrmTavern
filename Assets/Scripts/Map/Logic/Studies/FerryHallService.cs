using UnityEngine;

namespace WyrmTavern.FerryLanding
{
    public sealed class FerryHallService : MonoBehaviour
    {
        public const float TrayRadius = .38f;
        public static readonly Vector2 StartPosition = new Vector2(1.86f, 3.2f);

        [SerializeField] private SpriteRenderer stairGuest;
        [SerializeField] private SpriteRenderer[] seatedGuests;
        [SerializeField] private Sprite[] stairGuestPoses;

        private const float StandDuration = 1.05f;
        private const float StepIntoAisle = .59f;
        private const float Clearance = TrayRadius + FerryHallWalker.BodyRadius;
        private Vector3 seatLocalPosition;
        private int seatedSortingOrder;
        private float progress;
        private bool standRequested;
        private bool waiting;
        private Vector2 blockedByOwnerAt;

        public string ActionLabel => standRequested ? "请客人坐回去" : "请客人起身";
        public string GuestStatus => waiting ? "客人等你先过" :
            progress <= 0 ? "客人坐着" : progress >= 1 ? "客人站在走道" :
            standRequested ? "客人正在起身" : "客人正在落座";

        private void Awake()
        {
            seatLocalPosition = stairGuest.transform.localPosition;
            seatedSortingOrder = stairGuest.sortingOrder;
        }

        public void ResetSeats()
        {
            standRequested = false;
            waiting = false;
            SetPose(0f);
        }

        public void ToggleStairGuest()
        {
            standRequested = !standRequested;
            waiting = false;
        }

        public bool CanEnter(Vector2 floorPosition)
        {
            if (TouchesOwner(stairGuest.transform.position, floorPosition)) return false;
            foreach (var guest in seatedGuests)
                if (TouchesOwner(guest.transform.position, floorPosition)) return false;
            return true;
        }

        public void Advance(float elapsed, Vector2 ownerFloor)
        {
            if (waiting && ownerFloor == blockedByOwnerAt) return;
            waiting = false;
            float next = Mathf.MoveTowards(progress, standRequested ? 1f : 0f, elapsed / StandDuration);
            if (next == progress) return;

            // Check the swept step so the guest can pause and resume safely even during a long frame.
            Vector3 from = stairGuest.transform.position;
            Vector3 to = stairGuest.transform.parent.TransformPoint(LocalPositionAt(next));
            float nearestX = Mathf.Clamp(ownerFloor.x, Mathf.Min(from.x, to.x), Mathf.Max(from.x, to.x));
            if (TouchesOwner(new Vector3(nearestX, from.y, 0f), ownerFloor))
            {
                blockedByOwnerAt = ownerFloor;
                waiting = true;
                return;
            }
            SetPose(next);
        }

        private static bool TouchesOwner(Vector3 projected, Vector2 ownerFloor)
        {
            Vector2 center = new Vector2(projected.x, projected.y / FerryHallWalker.DepthScale);
            return (ownerFloor - center).sqrMagnitude < Clearance * Clearance;
        }

        private Vector3 LocalPositionAt(float phase)
        {
            float step = Mathf.SmoothStep(0f, StepIntoAisle, Mathf.InverseLerp(.18f, 1f, phase));
            return seatLocalPosition + Vector3.left * step;
        }

        private void SetPose(float phase)
        {
            progress = phase;
            stairGuest.transform.localPosition = LocalPositionAt(phase);
            stairGuest.sprite = stairGuestPoses[phase < .12f ? 0 : phase < .55f ? 1 : 2];
            stairGuest.sortingOrder = phase < .7f ? seatedSortingOrder :
                -Mathf.RoundToInt(stairGuest.transform.position.y / FerryHallWalker.DepthScale * 100f) + 1;
        }
    }
}
