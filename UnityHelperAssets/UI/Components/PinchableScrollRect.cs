using UnityEngine;
using UnityEngine.UI;


    /// <summary>
    /// A ScrollRect subclass that supports pinch-to-zoom (touch) and scroll-wheel zoom (PC),
    /// with zoom centered on the pinch midpoint or mouse cursor.
    /// </summary>
    public class PinchableScrollRect : ScrollRect {

        // ── Inspector-tunable fields ──────────────────────────────────────────
        [SerializeField] protected float _minZoom = 1f;
        [SerializeField] protected float _maxZoom = 10f;
        [SerializeField] private float _zoomLerpSpeed = 8f;          // Increased for snappier feel
        [SerializeField] private float _mouseWheelSensitivity = 1f;

        // ── Runtime state ─────────────────────────────────────────────────────
        public float _currentZoom = 1f;

        private bool  _isPinching             = false;
        private float _startPinchDist         = 0f;
        private float _startPinchZoom         = 1f;
        private Vector2 _startPinchCenterPosition  = Vector2.zero;
        private Vector2 _startPinchScreenPosition  = Vector2.zero;
        private bool  _blockPan               = false;

        // ─────────────────────────────────────────────────────────────────────
        // Unity lifecycle
        // ─────────────────────────────────────────────────────────────────────

        protected override void Awake() {
            base.Awake();                          // FIX: was missing — ScrollRect needs its own Awake
            Input.multiTouchEnabled = true;
        }

        protected virtual void Update() {
            HandleTouchInput();
            HandleMouseWheelInput();
            SmoothApplyZoom();
            ClampContentToViewport();
        }

        // Prevent panning while a pinch gesture (or its immediate aftermath) is active
        protected override void SetContentAnchoredPosition(Vector2 position) {
            if (_isPinching || _blockPan) return;
            base.SetContentAnchoredPosition(position);
            ClampContentToViewport();
        }

        // ─────────────────────────────────────────────────────────────────────
        // Input handlers
        // ─────────────────────────────────────────────────────────────────────

        private void HandleTouchInput() {
            if (Input.touchCount == 2) {
                if (!_isPinching) {
                    _isPinching = true;
                    OnPinchStart();
                }
                OnPinch();
            } else {
                if (_isPinching) {
                    _isPinching = false;
                }
                // FIX: also unblock pan when only 1 finger remains (was only unblocking at 0)
                if (Input.touchCount <= 1) {
                    _blockPan = false;
                }
            }
        }

        private void HandleMouseWheelInput() {
            float scrollDelta = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scrollDelta) <= float.Epsilon) return;

            _currentZoom *= 1f + scrollDelta * _mouseWheelSensitivity;
            _currentZoom  = Mathf.Clamp(_currentZoom, _minZoom, _maxZoom);

            _startPinchScreenPosition = Input.mousePosition;
            SetZoomPivotFromScreenPoint(_startPinchScreenPosition);
        }

        // Smoothly lerp the content's local scale toward the target zoom
        private void SmoothApplyZoom() {
            float targetScale = _currentZoom;
            if (Mathf.Abs(content.localScale.x - targetScale) > 0.001f) {
                content.localScale = Vector3.Lerp(
                    content.localScale,
                    Vector3.one * targetScale,
                    _zoomLerpSpeed * Time.deltaTime
                );
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Pinch helpers
        // ─────────────────────────────────────────────────────────────────────

        private void OnPinchStart() {
            Vector2 pos1 = Input.touches[0].position;
            Vector2 pos2 = Input.touches[1].position;

            _startPinchScreenPosition = (pos1 + pos2) * 0.5f;

            // FIX: removed erroneous "* _startPinchScreenPosition.x" — distance is purely
            //      spatial and must not scale with screen coordinate values
            _startPinchDist  = PinchDistanceInContentSpace(pos1, pos2);
            _startPinchZoom  = _currentZoom;

            SetZoomPivotFromScreenPoint(_startPinchScreenPosition);

            _blockPan = true;
        }

        private void OnPinch() {
            Vector2 pos1 = Input.touches[0].position;
            Vector2 pos2 = Input.touches[1].position;

            // FIX: removed erroneous "* centerOfTouch.x" — same bug as in OnPinchStart
            float currentPinchDist = PinchDistanceInContentSpace(pos1, pos2);

            // Guard against a zero start distance to avoid divide-by-zero
            if (_startPinchDist < float.Epsilon) return;

            _currentZoom = (currentPinchDist / _startPinchDist) * _startPinchZoom;
            _currentZoom = Mathf.Clamp(_currentZoom, _minZoom, _maxZoom);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Shared utility: reposition the content pivot under a screen point so
        // that zooming expands/contracts around that point.
        // Extracted to remove the duplicated block that existed in both the
        // mouse-wheel handler and OnPinchStart.
        // ─────────────────────────────────────────────────────────────────────

        private void SetZoomPivotFromScreenPoint(Vector2 screenPoint) {
            // Convert the screen point to local content space
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                content, screenPoint, null, out _startPinchCenterPosition);

            Vector2 pivotOffset    = new Vector2(content.pivot.x * content.rect.width,
                                                  content.pivot.y * content.rect.height);
            Vector2 posFromBottomLeft = pivotOffset + _startPinchCenterPosition;

            Vector2 newPivot = new Vector2(
                posFromBottomLeft.x / content.rect.width,
                posFromBottomLeft.y / content.rect.height
            );

            SetPivot(content, newPivot);
        }

        // Returns the distance between two touch points measured in content-local space
        private float PinchDistanceInContentSpace(Vector2 screenPos1, Vector2 screenPos2) {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screenPos1, null, out Vector2 local1);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screenPos2, null, out Vector2 local2);
            return Vector2.Distance(local1, local2);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Bounds clamping — keeps content edge-to-edge inside the viewport.
        //
        // Strategy:
        //   • The scaled content size is compared against the viewport size.
        //   • For each axis: if scaled content >= viewport, clamp so no gap
        //     appears at either edge. If scaled content < viewport (zoom-out
        //     below viewport size, which should not normally happen given
        //     _minZoom = 1), center it instead.
        //   • We work in the viewport's local space via anchoredPosition so
        //     the calculation is independent of canvas scale / screen DPI.
        // ─────────────────────────────────────────────────────────────────────

        private void ClampContentToViewport() {
            if (content == null || viewport == null) return;

            // Scaled size of the content in local units
            Vector2 contentSize  = content.rect.size * content.localScale;
            // Size of the visible viewport
            Vector2 viewportSize = viewport.rect.size;

            // Current anchored position of content (relative to viewport)
            Vector2 pos = content.anchoredPosition;

            // For each axis compute the allowed min/max anchored position.
            //
            //  • pivot shifts where anchoredPosition = 0 sits inside the content,
            //    so we must account for it:
            //      leftEdge  = pos.x - pivot.x * contentSize.x
            //      rightEdge = leftEdge + contentSize.x
            //
            //  • We want:  leftEdge  >= 0            (no gap on left/bottom)
            //              rightEdge <= viewportSize  (no gap on right/top)
            //
            //  Solving for pos:
            //      minPos = pivot * contentSize          (left/bottom flush)
            //      maxPos = viewportSize - (1-pivot) * contentSize  (right/top flush)

            float pivotX  = content.pivot.x;
            float pivotY  = content.pivot.y;

            float minX = pivotX * contentSize.x;
            float maxX = viewportSize.x - (1f - pivotX) * contentSize.x;

            float minY = pivotY * contentSize.y;
            float maxY = viewportSize.y - (1f - pivotY) * contentSize.y;

            // If content is narrower/shorter than the viewport (e.g. zoom < 1),
            // center it on that axis rather than clamping to an invalid range.
            if (contentSize.x < viewportSize.x) {
                pos.x = viewportSize.x * 0.5f;
            } else {
                pos.x = Mathf.Clamp(pos.x, maxX, minX);
            }

            if (contentSize.y < viewportSize.y) {
                pos.y = viewportSize.y * 0.5f;
            } else {
                pos.y = Mathf.Clamp(pos.y, maxY, minY);
            }

            content.anchoredPosition = pos;
        }

        // Adjusts the pivot without visually moving the RectTransform
        private static void SetPivot(RectTransform rectTransform, Vector2 pivot) {
            if (rectTransform == null) return;

            Vector2 size       = rectTransform.rect.size;
            Vector2 deltaPivot = rectTransform.pivot - pivot;

            // FIX: was incorrectly using Vector3 constructor for a 2D operation;
            //      also scale is already applied by ScrollRect — multiply only by localScale.x
            Vector3 deltaPosition = new Vector3(
                deltaPivot.x * size.x,
                deltaPivot.y * size.y,
                0f
            ) * rectTransform.localScale.x;

            rectTransform.pivot         = pivot;
            rectTransform.localPosition -= deltaPosition;
        }

    } // class PinchableScrollRect