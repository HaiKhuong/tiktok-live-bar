using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class ClubStrobeLight : MonoBehaviour
    {
        private Light strobe;
        private float phase;
        private Renderer lensRenderer;
        private Renderer flareRenderer;
        private Material lensMaterial;
        private Material flareMaterial;

        public void Initialize(Light target, float offset, Renderer lens = null)
        {
            strobe = target;
            phase = offset;
            lensRenderer = lens;
            if (lensRenderer != null)
            {
                lensMaterial = GameMaterials.Club(new Color(0.18f, 0.2f, 0.25f), Color.black);
                lensRenderer.sharedMaterial = lensMaterial;
            }

            GameObject flareObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flareObj.name = "Strobe Flare";
            Destroy(flareObj.GetComponent<Collider>());
            flareObj.transform.SetParent(transform, false);
            flareObj.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            flareObj.transform.localScale = new Vector3(1.6f, 1.1f, 1f);
            flareRenderer = flareObj.GetComponent<Renderer>();
            flareMaterial = GameMaterials.AdditiveSoftGlow(new Color(1f, 1f, 1f, 0f));
            flareRenderer.sharedMaterial = flareMaterial;
        }

        private void Update()
        {
            if (strobe == null) return;
            float beat = ClubBeatClock.Beat;
            int beatIndex = Mathf.FloorToInt(beat);
            float beatPhase = beat - beatIndex;
            bool dropWindow = beatIndex % 32 >= 28;
            bool dropFlash = Mathf.Repeat(Time.time * 11f + phase, 1f) < 0.2f;
            bool barAccent = beatIndex % 4 == 0 && beatPhase < 0.14f;
            float flashLevel = dropWindow && dropFlash ? 1f : barAccent ? 0.65f : 0f;
            strobe.intensity = flashLevel > 0.9f ? 34f : flashLevel > 0f ? 18f : 0f;

            if (lensMaterial != null)
                lensMaterial.SetColor("_EmissionColor", Color.white * flashLevel);
            if (flareMaterial != null)
                flareMaterial.SetColor("_Color", new Color(0.92f, 0.96f, 1f, flashLevel * 0.85f));
            if (flareRenderer != null && Camera.main != null)
                flareRenderer.transform.rotation = Camera.main.transform.rotation;
        }
    }
}
