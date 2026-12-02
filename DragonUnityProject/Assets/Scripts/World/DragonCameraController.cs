using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DragonCameraController : MonoBehaviour
    {
        private Camera cam;
        private Rect worldBounds;
        private Vector3 targetPos;
        private float targetOrthoSize = 8.2f;
        private float focusUntil;
        private float roamTimer;
        private float nextWideRestAt;
        private float wideRestUntil;
        private Vector3 roamOrigin;
        private Vector3 dragonAreaCenter;
        private float dragonSpanX = 6f;
        private float dragonSpanY = 4f;
        private Transform followTarget;
        private Vector3 followOffset;
        private Vector3 basePos;
        private float shakeUntil;
        private float shakeDuration = 0.01f;
        private float shakeAmplitude;
        private bool bossLocked;
        private bool fullMapOverview;
        private Vector3 bossLockCenter;
        private float bossLockOrtho = 13.8f;

        private const float DefaultOrthoSize = 8.2f;
        private const float WideRestOrthoSize = 16.5f;
        private const float FocusOrthoSize = 4.8f;
        private const float FocusVerticalOffsetRatio = 0.35f;
        private const float BossVerticalOffsetRatio = 0.24f;

        public event System.Action OnWideRestStarted;
        public bool IsFocused => Time.unscaledTime < focusUntil;
        public Transform FocusedTarget => IsFocused ? followTarget : null;
        public bool IsInWideRest => Time.unscaledTime < wideRestUntil;
        public bool IsWideRestDue => Time.unscaledTime >= nextWideRestAt;

        public void Initialize(Rect bounds)
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = DefaultOrthoSize;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.12f, 1f);
            worldBounds = bounds;
            targetPos = new Vector3(0f, 0f, -10f);
            transform.position = targetPos;
            basePos = targetPos;
            nextWideRestAt = Time.unscaledTime + 20f;
        }

        /// <summary>Adds a short screen shake (strongest active shake wins).</summary>
        public void Shake(float amplitude, float duration)
        {
            float now = Time.unscaledTime;
            float remaining = now < shakeUntil ? shakeAmplitude * ((shakeUntil - now) / Mathf.Max(0.01f, shakeDuration)) : 0f;
            if (amplitude < remaining) return;
            shakeAmplitude = Mathf.Min(amplitude, 0.8f);
            shakeDuration = Mathf.Max(0.05f, duration);
            shakeUntil = now + shakeDuration;
        }

        public void FocusOn(Vector3 worldPos, float durationSeconds = 3.5f, float orthoSize = FocusOrthoSize)
        {
            followTarget = null;
            followOffset = Vector3.zero;
            ApplyFocusPosition(worldPos, durationSeconds, orthoSize);
        }

        public void FocusOn(Transform target, Vector3 offset, float durationSeconds = 3.5f, float orthoSize = FocusOrthoSize)
        {
            followTarget = target;
            followOffset = offset;
            Vector3 worldPos = target != null ? target.position + offset : Vector3.zero;
            ApplyFocusPosition(worldPos, durationSeconds, orthoSize);
        }

        private void ApplyFocusPosition(Vector3 worldPos, float durationSeconds, float orthoSize)
        {
            focusUntil = Time.unscaledTime + Mathf.Clamp(durationSeconds, 1.5f, 30f);
            float verticalOffset = orthoSize * FocusVerticalOffsetRatio;
            targetPos = new Vector3(worldPos.x, worldPos.y + verticalOffset, -10f);
            targetOrthoSize = orthoSize;
        }

        public void FocusPair(Vector3 a, Vector3 b, float durationSeconds = 4f)
        {
            Vector3 mid = (a + b) * 0.5f;
            float dist = Vector2.Distance(a, b);
            float size = Mathf.Clamp(dist * 0.55f + 2.8f, 4.5f, 10.5f);
            FocusOn(mid, durationSeconds, size);
        }

        public void ReleaseFocus()
        {
            focusUntil = 0f;
            followTarget = null;
            followOffset = Vector3.zero;
        }

        public void SetBossLock(bool locked, Vector3 center = default, float orthoSize = 13.8f)
        {
            bossLocked = locked;
            bossLockCenter = center;
            bossLockOrtho = orthoSize;
            if (locked)
                wideRestUntil = 0f;
            else
                nextWideRestAt = Time.unscaledTime + 24f;
        }

        public void ClearFocus()
        {
            focusUntil = 0f;
            followTarget = null;
            followOffset = Vector3.zero;
        }

        public void SetFullMapOverview(bool enabled)
        {
            fullMapOverview = enabled;
            if (enabled)
            {
                ClearFocus();
                wideRestUntil = 0f;
            }
        }

        public void SetRoamTarget(Vector3 pos)
        {
            roamOrigin = pos;
        }

        public void SetDragonArea(Vector3 center, float spanX, float spanY)
        {
            dragonAreaCenter = center;
            dragonSpanX = Mathf.Max(2f, spanX);
            dragonSpanY = Mathf.Max(2f, spanY);
        }

        private void LateUpdate()
        {
            if (cam == null) return;

            if (fullMapOverview)
            {
                followTarget = null;
                float fitH = worldBounds.height > 0.1f ? worldBounds.height * 0.5f : 14f;
                float fitW = worldBounds.width > 0.1f ? (worldBounds.width * 0.5f) / Mathf.Max(0.2f, cam.aspect) : 25f;
                float fullOrtho = Mathf.Max(fitH, fitW) * 1.04f;
                Vector3 center = new(worldBounds.center.x, worldBounds.center.y, -10f);
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, fullOrtho, Time.unscaledDeltaTime * 8f);
                basePos = Vector3.Lerp(basePos, center, Time.unscaledDeltaTime * 8f);
                transform.position = basePos;
                return;
            }

            if (Time.unscaledTime < focusUntil)
            {
                if (followTarget != null)
                {
                    float verticalOffset = targetOrthoSize * FocusVerticalOffsetRatio;
                    Vector3 pos = followTarget.position + followOffset;
                    targetPos = new Vector3(pos.x, pos.y + verticalOffset, -10f);
                }
            }
            else if (bossLocked)
            {
                followTarget = null;
                targetOrthoSize = bossLockOrtho;
                float verticalOffset = bossLockOrtho * BossVerticalOffsetRatio;
                targetPos = new Vector3(bossLockCenter.x, bossLockCenter.y + verticalOffset, -10f);
            }
            else
            {
                followTarget = null;
                if (Time.unscaledTime >= nextWideRestAt)
                {
                    wideRestUntil = Time.unscaledTime + 10.0f;
                    nextWideRestAt = Time.unscaledTime + 32.0f;
                    OnWideRestStarted?.Invoke();
                }

                roamTimer += Time.deltaTime * 0.25f;
                if (Time.unscaledTime < wideRestUntil)
                {
                    float sweepX = Mathf.Min(dragonSpanX * 0.45f, 16.0f);
                    float sweepY = Mathf.Min(dragonSpanY * 0.45f, 9.0f);
                    float panX = Mathf.Sin(roamTimer * 0.85f) * sweepX;
                    float panY = Mathf.Cos(roamTimer * 0.6f) * sweepY;
                    targetPos = new Vector3(dragonAreaCenter.x + panX, dragonAreaCenter.y + panY, -10f);
                    targetOrthoSize = WideRestOrthoSize;
                }
                else
                {
                    float panX = Mathf.Sin(roamTimer) * 4.5f;
                    float panY = Mathf.Cos(roamTimer * 0.7f) * 2.5f;
                    targetPos = new Vector3(roamOrigin.x + panX, roamOrigin.y + panY, -10f);
                    targetOrthoSize = DefaultOrthoSize;
                }
            }

            float maxFitOrthoH = worldBounds.height > 0.1f ? worldBounds.height * 0.5f : 14f;
            float maxFitOrthoW = worldBounds.width > 0.1f ? (worldBounds.width * 0.5f) / Mathf.Max(0.2f, cam.aspect) : 14f;
            float maxSafeOrtho = Mathf.Max(2.0f, Mathf.Min(maxFitOrthoH, maxFitOrthoW) - 0.02f);
            targetOrthoSize = Mathf.Min(targetOrthoSize, maxSafeOrtho);

            cam.orthographicSize = Mathf.Min(Mathf.Lerp(cam.orthographicSize, targetOrthoSize, Time.deltaTime * 2.4f), maxSafeOrtho);
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;

            float minX = worldBounds.xMin + halfW;
            float maxX = worldBounds.xMax - halfW;
            float minY = worldBounds.yMin + halfH;
            float maxY = worldBounds.yMax - halfH;

            float clampedX = minX <= maxX ? Mathf.Clamp(targetPos.x, minX, maxX) : 0f;
            float clampedY = minY <= maxY ? Mathf.Clamp(targetPos.y, minY, maxY) : 0f;
            Vector3 desired = new(clampedX, clampedY, -10f);
            basePos = Vector3.Lerp(basePos, desired, Time.deltaTime * 3.8f);
            basePos.x = minX <= maxX ? Mathf.Clamp(basePos.x, minX, maxX) : 0f;
            basePos.y = minY <= maxY ? Mathf.Clamp(basePos.y, minY, maxY) : 0f;

            Vector3 shake = Vector3.zero;
            float now = Time.unscaledTime;
            if (now < shakeUntil)
            {
                float k = (shakeUntil - now) / shakeDuration;
                Vector2 r = Random.insideUnitCircle * (shakeAmplitude * k);
                shake = new Vector3(r.x, r.y, 0f);
            }
            Vector3 finalPos = basePos + shake;
            finalPos.x = minX <= maxX ? Mathf.Clamp(finalPos.x, minX, maxX) : 0f;
            finalPos.y = minY <= maxY ? Mathf.Clamp(finalPos.y, minY, maxY) : 0f;
            transform.position = finalPos;
        }
    }
}

