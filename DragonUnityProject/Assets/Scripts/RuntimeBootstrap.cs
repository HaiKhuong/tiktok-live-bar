using UnityEngine;

namespace TikTokLiveGame
{
    public static class RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (Object.FindFirstObjectByType<DragonGameController>() != null) return;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Screen.SetResolution(540, 960, false);

            GameObject root = new("LongTocDaiChien");

            GameObject mapObj = new("DragonMap8x8");
            mapObj.transform.SetParent(root.transform, false);
            DragonMapBuilder mapBuilder = mapObj.AddComponent<DragonMapBuilder>();
            mapBuilder.Build();
            DragonMapZoneEditor zoneEditor = mapObj.AddComponent<DragonMapZoneEditor>();
            zoneEditor.Initialize(mapBuilder.Terrain);

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
            }
            DragonCameraController camController = mainCam.gameObject.AddComponent<DragonCameraController>();
            camController.Initialize(mapBuilder.WorldBounds);

            root.AddComponent<AvatarService>();
            GameObject sfxObj = new("DragonSfx");
            sfxObj.transform.SetParent(root.transform, false);
            sfxObj.AddComponent<DragonSfxPlayer>();

            GameObject voiceObj = new("DragonVoice");
            voiceObj.transform.SetParent(root.transform, false);
            voiceObj.AddComponent<DragonVoicePlayer>();

            AudioClip bgmClip = Resources.Load<AudioClip>("Audio/bgm_main");
            if (bgmClip != null)
            {
                GameObject bgmObj = new("DragonBgm");
                bgmObj.transform.SetParent(root.transform, false);
                AudioSource bgmSource = bgmObj.AddComponent<AudioSource>();
                bgmSource.clip = bgmClip;
                bgmSource.volume = 0.07f;
                bgmSource.loop = true;
                bgmSource.spatialBlend = 0f;
                bgmSource.playOnAwake = false;
                bgmSource.Play();
            }

            TikTokWebSocketClient client = root.AddComponent<TikTokWebSocketClient>();

            GameObject managerObj = new("DragonManager");
            managerObj.transform.SetParent(root.transform, false);
            DragonManager dragonManager = managerObj.AddComponent<DragonManager>();
            dragonManager.Initialize(mapBuilder, camController);
            zoneEditor.Initialize(mapBuilder.Terrain, camController, dragonManager);

            DragonGameController controller = root.AddComponent<DragonGameController>();
            controller.Initialize(client, dragonManager);
        }
    }
}

