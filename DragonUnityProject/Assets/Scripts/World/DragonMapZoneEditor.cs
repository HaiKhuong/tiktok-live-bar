using UnityEngine;

namespace TikTokLiveGame
{
    /// <summary>
    /// Press F4 in-game to paint Walkable / Elevated / Slope / Blocked zones on the map
    /// and save directly to StreamingAssets/Map/map_zones.json.
    /// </summary>
    public sealed class DragonMapZoneEditor : MonoBehaviour
    {
        public static bool IsAnyEditorActive { get; private set; }

        private DragonMapTerrain terrain;
        private DragonCameraController cameraController;
        private DragonManager dragonManager;
        private bool editorActive;
        private MapZoneType brushZone = MapZoneType.Blocked;
        private int brushRadius = 1; // 0 = 1x1, 1 = 3x3
        private float brushElevation = 0.7f;
        private string statusMessage = string.Empty;
        private float statusUntil;

        private Texture2D whiteTex;

        public bool IsEditorActive => editorActive;

        public void Initialize(DragonMapTerrain mapTerrain, DragonCameraController cam = null, DragonManager manager = null)
        {
            terrain = mapTerrain;
            cameraController = cam;
            dragonManager = manager;
        }

        private void EnsureTex()
        {
            if (whiteTex != null) return;
            whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F4))
            {
                editorActive = !editorActive;
                IsAnyEditorActive = editorActive;
                cameraController ??= Object.FindFirstObjectByType<DragonCameraController>();
                dragonManager ??= Object.FindFirstObjectByType<DragonManager>();
                cameraController?.SetFullMapOverview(editorActive);
                dragonManager?.SetZoneEditorHidden(editorActive);
                statusMessage = editorActive ? "Bật Zone Editor (F4 để tắt)" : string.Empty;
                statusUntil = Time.unscaledTime + 2.5f;
            }

            if (!editorActive || terrain == null) return;

            // Paint with left mouse button outside top toolbar (135px)
            if (Input.GetMouseButton(0) && Input.mousePosition.y < Screen.height - 135f)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 mp = Input.mousePosition;
                    mp.z = Mathf.Abs(cam.transform.position.z);
                    Vector3 world = cam.ScreenToWorldPoint(mp);
                    if (terrain.WorldToCell(new Vector2(world.x, world.y), out int c, out int r))
                    {
                        for (int dr = -brushRadius; dr <= brushRadius; dr++)
                        {
                            for (int dc = -brushRadius; dc <= brushRadius; dc++)
                                terrain.SetCell(c + dc, r + dr, brushZone, brushElevation);
                        }
                        terrain.RebuildWalkableCache();
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!editorActive || terrain == null) return;
            EnsureTex();

            Camera cam = Camera.main;
            if (cam != null)
            {
                for (int r = 0; r < terrain.Rows; r++)
                {
                    for (int c = 0; c < terrain.Cols; c++)
                    {
                        MapZoneType z = terrain.GetZone(c, r);
                        if (z == MapZoneType.Walkable) continue;

                        Vector2 center = terrain.CellToWorldCenter(c, r);
                        Vector3 p0 = cam.WorldToScreenPoint(new Vector3(center.x - terrain.CellWidth * 0.5f, center.y - terrain.CellHeight * 0.5f, 0f));
                        Vector3 p1 = cam.WorldToScreenPoint(new Vector3(center.x + terrain.CellWidth * 0.5f, center.y + terrain.CellHeight * 0.5f, 0f));
                        if (p0.z < 0f || p1.z < 0f) continue;

                        float sx = p0.x;
                        float sy = Screen.height - p1.y;
                        float sw = Mathf.Max(2f, p1.x - p0.x);
                        float sh = Mathf.Max(2f, p1.y - p0.y);

                        GUI.color = z switch
                        {
                            MapZoneType.Blocked => new Color(0.95f, 0.2f, 0.2f, 0.36f),
                            MapZoneType.Elevated => new Color(1f, 0.78f, 0.15f, 0.34f),
                            MapZoneType.Slope => new Color(0.25f, 0.78f, 1f, 0.34f),
                            _ => new Color(0.2f, 0.9f, 0.4f, 0.15f)
                        };
                        GUI.DrawTexture(new Rect(sx, sy, sw - 1f, sh - 1f), whiteTex);
                    }
                }
                GUI.color = Color.white;
            }

            GUI.Box(new Rect(10f, 10f, Mathf.Min(520f, Screen.width - 20f), 118f), "MAP ZONE EDITOR (F4)");

            GUILayout.BeginArea(new Rect(18f, 34f, Mathf.Min(504f, Screen.width - 36f), 90f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(brushZone == MapZoneType.Walkable, "Đi được (Xanh)", "Button")) brushZone = MapZoneType.Walkable;
            if (GUILayout.Toggle(brushZone == MapZoneType.Elevated, "Vùng Cao", "Button")) brushZone = MapZoneType.Elevated;
            if (GUILayout.Toggle(brushZone == MapZoneType.Slope, "Dốc", "Button")) brushZone = MapZoneType.Slope;
            if (GUILayout.Toggle(brushZone == MapZoneType.Blocked, "Vùng Cấm (Đỏ)", "Button")) brushZone = MapZoneType.Blocked;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Cọ: {(brushRadius == 0 ? "1x1" : "3x3")}", GUILayout.Width(65f));
            if (GUILayout.Button("1x1", GUILayout.Width(42f))) brushRadius = 0;
            if (GUILayout.Button("3x3", GUILayout.Width(42f))) brushRadius = 1;
            GUILayout.Label($"Độ cao: {brushElevation:0.0}", GUILayout.Width(82f));
            brushElevation = GUILayout.HorizontalSlider(brushElevation, 0f, 1.5f, GUILayout.Width(100f));
            if (GUILayout.Button("Lưu JSON", GUILayout.Width(80f)))
            {
                terrain.SaveToJson();
                statusMessage = "Đã lưu map_zones.json!";
                statusUntil = Time.unscaledTime + 3f;
            }
            if (GUILayout.Button("Mặc định", GUILayout.Width(72f)))
            {
                terrain.BuildDefaultZones();
                statusMessage = "Đã reset mặc định!";
                statusUntil = Time.unscaledTime + 3f;
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(statusMessage) && Time.unscaledTime < statusUntil)
                GUILayout.Label(statusMessage);

            GUILayout.EndArea();
        }
    }
}
