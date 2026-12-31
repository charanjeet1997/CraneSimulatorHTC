using UISystem;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// Keeps the visible popup or screen in front of the trainee and in front of walls and consoles.
    /// Moves only the views placed below it. Runs in unscaled time, because it is needed while the session is paused.
    /// </summary>
    public sealed class TraineeFollower : MonoBehaviour
    {
        [SerializeField] private Transform head;

        [Header("Placement")]
        [SerializeField, Min(0.4f)] private float distance = 1.25f;
        [SerializeField] private float heightOffset = -0.08f;
        [Tooltip("The view stays still until the trainee turns or moves this far.")]
        [SerializeField] private float maxAngle = 42f;
        [SerializeField] private float maxOffset = 0.5f;
        [SerializeField, Min(0.05f)] private float moveSeconds = 0.35f;

        [Header("Obstacles")]
        [Tooltip("The view comes closer instead of going into these objects.")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField, Min(0.3f)] private float minDistance = 0.45f;
        [SerializeField, Min(0f)] private float obstacleGap = 0.08f;

        private const int SamplesPerSide = 5;
        private const float SampleRadius = 0.06f;
        private const float ObstacleCheckInterval = 0.2f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private Vector3 _fullScale;
        private Vector3 _anchorPosition;
        private float _anchorYaw;
        private bool _placed;
        private Vector3 _velocity;
        private float _nextObstacleCheck;
        private float _targetCloseness = 1f;
        private float _closeness = 1f;
        private float _closenessVelocity;

        #region UNITY_LIFECYCLE
        private void Awake()
        {
            _fullScale = transform.localScale;
        }

        private void LateUpdate()
        {
            BaseUI view = ViewController.Instance.CurrentPopup != null
                ? ViewController.Instance.CurrentPopup
                : ViewController.Instance.CurrentScreen;
            if (view == null || view.transform.parent != transform)
            {
                _placed = false; // the next view opens in front of the trainee at once
                return;
            }

            UpdateAnchor();
            Vector3 offset = Quaternion.Euler(0f, _anchorYaw, 0f) * Vector3.forward * distance + Vector3.up * heightOffset;
            if (Time.unscaledTime >= _nextObstacleCheck)
            {
                _nextObstacleCheck = Time.unscaledTime + ObstacleCheckInterval;
                _targetCloseness = FindCloseness(offset, ((RectTransform)view.transform).rect.size);
            }
            Move(_anchorPosition + offset * _targetCloseness);
            transform.rotation = Quaternion.Euler(0f, _anchorYaw, 0f);
        }
        #endregion

        #region PRIVATE_METHODS
        private void UpdateAnchor()
        {
            float yaw = head.eulerAngles.y;
            bool stays = _placed && Vector3.Distance(head.position, _anchorPosition) <= maxOffset * _targetCloseness &&
                         Mathf.Abs(Mathf.DeltaAngle(yaw, _anchorYaw)) <= maxAngle;
            if (stays) return;

            _anchorPosition = head.position;
            _anchorYaw = yaw;
            _nextObstacleCheck = 0f;
        }

        private void Move(Vector3 target)
        {
            if (_placed)
            {
                float deltaTime = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
                transform.position = Vector3.SmoothDamp(transform.position, target, ref _velocity, moveSeconds, Mathf.Infinity, deltaTime);
                _closeness = Mathf.SmoothDamp(_closeness, _targetCloseness, ref _closenessVelocity, moveSeconds, Mathf.Infinity, deltaTime);
            }
            else
            {
                _placed = true;
                _velocity = Vector3.zero;
                _closenessVelocity = 0f;
                transform.position = target;
                _closeness = _targetCloseness;
            }
            // Closer and smaller by the same factor: the view looks equally large to the trainee.
            transform.localScale = _fullScale * _closeness;
        }

        /// <summary>1 = full distance. Smaller when something stands between the trainee and the view.</summary>
        private float FindCloseness(Vector3 offset, Vector2 size)
        {
            Vector3 right = Quaternion.Euler(0f, _anchorYaw, 0f) * Vector3.right;
            Vector2 halfSize = size * (0.5f * _fullScale.x);
            float closeness = 1f;
            for (int x = 0; x < SamplesPerSide; x++)
            {
                for (int y = 0; y < SamplesPerSide; y++)
                {
                    float u = 2f * x / (SamplesPerSide - 1) - 1f;
                    float v = 2f * y / (SamplesPerSide - 1) - 1f;
                    Vector3 ray = offset + right * (u * halfSize.x) + Vector3.up * (v * halfSize.y);
                    float length = ray.magnitude;
                    int count = Physics.SphereCastNonAlloc(_anchorPosition, SampleRadius, ray / length, _hits,
                        length + obstacleGap, obstacleMask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                    {
                        // Not the trainee's own body
                        if (_hits[i].distance <= 0f || _hits[i].collider is CharacterController) continue;
                        closeness = Mathf.Min(closeness, (_hits[i].distance - obstacleGap) / length);
                    }
                }
            }
            return Mathf.Max(closeness, minDistance / distance);
        }
        #endregion
    }
}
