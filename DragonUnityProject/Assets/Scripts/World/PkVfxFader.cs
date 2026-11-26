using UnityEngine;

namespace TikTokLiveGame
{
    /// <summary>
    /// Lightweight self-destroying sprite particle: moves, scales, spins and fades over its lifetime.
    /// </summary>
    public sealed class PkVfxFader : MonoBehaviour
    {
        public SpriteRenderer Sr;
        public float Life = 0.4f;
        public float Delay;
        public Color StartColor = Color.white;
        public Vector3 StartScale = Vector3.one;
        public Vector3 EndScale = Vector3.one;
        public Vector3 Velocity;
        public Vector3 Gravity;
        public float Drag;
        public float Spin;
        public float FadeInFraction;
        public float FadePower = 1f;

        private float age;

        public void Apply()
        {
            Evaluate(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Delay > 0f)
            {
                Delay -= dt;
                if (Sr != null) Sr.enabled = Delay <= 0f;
                if (Delay > 0f) return;
            }

            age += dt;
            Velocity += Gravity * dt;
            if (Drag > 0f) Velocity *= Mathf.Max(0f, 1f - Drag * dt);
            transform.position += Velocity * dt;
            if (Spin != 0f) transform.Rotate(0f, 0f, Spin * dt);

            float t = Mathf.Clamp01(age / Mathf.Max(0.01f, Life));
            Evaluate(t);
            if (age >= Life) Destroy(gameObject);
        }

        private void Evaluate(float t)
        {
            float ease = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.LerpUnclamped(StartScale, EndScale, ease);
            if (Sr == null) return;

            float a;
            if (FadeInFraction > 0f && t < FadeInFraction)
                a = t / FadeInFraction;
            else
                a = Mathf.Pow(1f - Mathf.InverseLerp(FadeInFraction, 1f, t), FadePower);

            Color c = StartColor;
            c.a *= Mathf.Clamp01(a);
            Sr.color = c;
        }
    }
}
