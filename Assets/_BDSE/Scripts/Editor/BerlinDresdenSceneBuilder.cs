using System.Collections.Generic;
using System.IO;
using BDSE.Route;
using BDSE.Streaming;
using BDSE.Traffic;
using BDSE.UI;
using BDSE.Vehicle;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UIButton = UnityEngine.UI.Button;
using UMesh = UnityEngine.Mesh;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Populates World_BerlinDresden.unity with playable unbranded Bus_C2, HUD, camera,
    /// rolling PBR terrain ribbon, oncoming metallic sedan traffic, GPS polyline, and props.
    /// </summary>
    public static class BerlinDresdenSceneBuilder
    {
        private const string WorldScenePath = "Assets/_BDSE/Scenes/World/World_BerlinDresden.unity";
        private const string TestTrackScenePath = "Assets/_BDSE/Scenes/World/TestTrack.unity";
        private const string TerrainMeshPath = "Assets/_BDSE/Art/World/Mesh_BerlinDresden_Terrain.asset";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [MenuItem("BDSE/Build Playable Berlin-Dresden")]
        public static string BuildPlayableScene()
        {
            var wd = SceneManager.GetActiveScene();
            if (wd.path != WorldScenePath)
            {
                wd = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Single);
            }

            var ab = GameObject.Find("Autobahn_Berlin_Dresden");
            var sc = ab != null ? ab.GetComponent<SplineContainer>() : null;
            if (ab == null || sc == null || sc.Splines.Count == 0)
            {
                return "ERROR: Autobahn_Berlin_Dresden spline missing.";
            }

            var oldCam = GameObject.Find("Main Camera");
            if (oldCam != null) Object.DestroyImmediate(oldCam);

            var mainLane = ab.GetComponent<SplineLanePath>();
            if (mainLane == null) mainLane = ab.AddComponent<SplineLanePath>();
            mainLane.RefreshCache();
            float roadLen = mainLane.TotalLengthMeters;

            var matGround = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Ground.mat");
            var matGps = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_GpsLine.mat");
            var matBusBody = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BusBody.mat");
            var matTire = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Tire.mat");
            var matGuardrail = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Guardrail.mat");
            var matSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Sky_Europe.mat");
            var routeAsset = AssetDatabase.LoadAssetAtPath<RouteConfig>("Assets/_BDSE/Data/Routes/Route_Berlin_Dresden.asset");

            if (matSky != null) RenderSettings.skybox = matSky;

            // 1. Build rolling PBR terrain ribbon mesh matching the 10 km curved Autobahn
            var oldTerrain = GameObject.Find("Autobahn_Terrain");
            if (oldTerrain != null) Object.DestroyImmediate(oldTerrain);
            BuildTerrainRibbon(mainLane, roadLen, matGround);

            // 2. Build oncoming traffic lane spline (offset -3.4 m, reversed Dresden -> Berlin)
            var oldOncoming = GameObject.Find("Autobahn_OncomingLane");
            if (oldOncoming != null) Object.DestroyImmediate(oldOncoming);
            var oncomingLane = BuildOncomingLane(mainLane, roadLen);

            // 3. Remove any previous migrated roots if re-running
            string[] migrateNames =
            {
                "Bus_C2", "EventSystem", "TouchControlsCanvas", "Main Camera",
                "RouteManager", "PassengerSystem", "SaveSystem", "WeatherParticles", "TrafficSystem"
            };
            for (int m = 0; m < migrateNames.Length; m++)
            {
                var prev = GameObject.Find(migrateNames[m]);
                if (prev != null) Object.DestroyImmediate(prev);
            }

            // 4. Open TestTrack additively and migrate core playable systems (NEVER save TestTrack!)
            var tt = EditorSceneManager.OpenScene(TestTrackScenePath, OpenSceneMode.Additive);
            var moved = new Dictionary<string, GameObject>();
            var ttRoots = tt.GetRootGameObjects();
            for (int i = 0; i < ttRoots.Length; i++)
            {
                var r = ttRoots[i];
                for (int m = 0; m < migrateNames.Length; m++)
                {
                    if (r.name == migrateNames[m])
                    {
                        SceneManager.MoveGameObjectToScene(r, wd);
                        moved[r.name] = r;
                        break;
                    }
                }
            }

            GameObject pausePanelRef = null;
            ParticleSystem rainRef = null;
            ParticleSystem snowRef = null;
            var ttWs = FindInScene(tt, "WorldSystems");
            if (ttWs != null)
            {
                var ttPause = ttWs.GetComponent<PauseController>();
                if (ttPause != null)
                {
                    var soP = new SerializedObject(ttPause);
                    pausePanelRef = soP.FindProperty("pausePanel")?.objectReferenceValue as GameObject;
                }
                var ttWfx = ttWs.GetComponent<WeatherEffectsBridge>();
                if (ttWfx != null)
                {
                    var soW = new SerializedObject(ttWfx);
                    rainRef = soW.FindProperty("rainParticles")?.objectReferenceValue as ParticleSystem;
                    snowRef = soW.FindProperty("snowParticles")?.objectReferenceValue as ParticleSystem;
                }
            }

            // Close TestTrack WITHOUT saving so local Preview_IrizarI6 stays untouched on disk
            EditorSceneManager.CloseScene(tt, true);
            SceneManager.SetActiveScene(wd);

            // 5. Sanitize Bus_C2: REMOVE local Preview_IrizarI6 & SteeringWheelAnimator, re-enable unbranded mesh renderers
            if (!moved.TryGetValue("Bus_C2", out var bus) || bus == null)
            {
                return "ERROR: Failed to migrate Bus_C2.";
            }

            var preview = bus.transform.Find("Preview_IrizarI6");
            if (preview != null) Object.DestroyImmediate(preview.gameObject);

            var steerAnim = bus.GetComponent<SteeringWheelAnimator>();
            if (steerAnim != null) Object.DestroyImmediate(steerAnim);

            EnableChildRenderer(bus.transform, "Body", matBusBody);
            EnableChildRenderer(bus.transform, "FrontWindshield", null);
            var wvTr = bus.transform.Find("WheelVisuals");
            if (wvTr != null)
            {
                for (int i = 0; i < wvTr.childCount; i++)
                {
                    var mr = wvTr.GetChild(i).GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.enabled = true;
                        if (matTire != null) mr.sharedMaterial = matTire;
                    }
                }
            }

            // Place Bus_C2 cleanly on the Autobahn right lane at d = 28 m
            mainLane.EvaluateAtDistance(28f, out Vector3 spawnPos, out Vector3 spawnFwd, out Vector3 spawnUp);
            Vector3 spawnRight = Vector3.Cross(spawnUp, spawnFwd).normalized;
            bus.transform.position = spawnPos + spawnRight * 2.6f + Vector3.up * 0.25f;
            bus.transform.rotation = Quaternion.LookRotation(spawnFwd, Vector3.up);
            var rb = bus.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = bus.transform.position;
                rb.rotation = bus.transform.rotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete; // Avoids Unity 6 PhysX ContinuousSpeculative + WheelCollider Mach-63 ejection bug
            }

            // Remove any MeshCollider on combined double-rail mesh (thin double-sided ribbon triggers physics ejections).
            // Autobahn_Terrain has a solid 560 m wide MeshCollider along the entire 10.17 km route so the bus never falls under the map.
            var rails = GameObject.Find("Autobahn_RoadMesh_Guardrails");
            if (rails != null)
            {
                var rmc = rails.GetComponent<MeshCollider>();
                if (rmc != null) Object.DestroyImmediate(rmc);
            }

            // 6. Wire WorldSystems
            var wdWs = GameObject.Find("WorldSystems");
            var wdWeather = wdWs.GetComponent<WeatherDayNightController>();
            var pauseCtrl = wdWs.GetComponent<PauseController>() ?? wdWs.AddComponent<PauseController>();
            var wfx = wdWs.GetComponent<WeatherEffectsBridge>() ?? wdWs.AddComponent<WeatherEffectsBridge>();
            var fo = wdWs.GetComponent<FloatingOrigin>();
            var cs = wdWs.GetComponent<ChunkStreamer>();

            AssignTransformRef(fo, bus.transform, "focusTarget", "target");
            AssignTransformRef(cs, bus.transform, "playerTransform", "target");
            if (fo != null)
            {
                var soFo = new SerializedObject(fo);
                var thr = soFo.FindProperty("thresholdMeters");
                if (thr != null) thr.floatValue = 15000f; // keeps world-space GPS line aligned across full 10 km route
                soFo.ApplyModifiedPropertiesWithoutUndo();
            }

            var soPause = new SerializedObject(pauseCtrl);
            if (pausePanelRef != null) soPause.FindProperty("pausePanel").objectReferenceValue = pausePanelRef;
            soPause.ApplyModifiedPropertiesWithoutUndo();

            var soWfx = new SerializedObject(wfx);
            soWfx.FindProperty("weatherController").objectReferenceValue = wdWeather;
            soWfx.FindProperty("busController").objectReferenceValue = bus.GetComponent<BusController>();
            soWfx.FindProperty("followTarget").objectReferenceValue = bus.transform;
            if (rainRef != null) soWfx.FindProperty("rainParticles").objectReferenceValue = rainRef;
            if (snowRef != null) soWfx.FindProperty("snowParticles").objectReferenceValue = snowRef;
            soWfx.ApplyModifiedPropertiesWithoutUndo();

            if (moved.TryGetValue("TouchControlsCanvas", out var canvasGo))
            {
                var statusStrip = canvasGo.transform.Find("StatusStrip");
                if (statusStrip != null)
                {
                    var liveHud = statusStrip.GetComponent<LiveDriveStatusHud>();
                    if (liveHud != null)
                    {
                        var soHud = new SerializedObject(liveHud);
                        soHud.FindProperty("weatherController").objectReferenceValue = wdWeather;
                        soHud.FindProperty("violationDetector").objectReferenceValue = null;
                        soHud.FindProperty("trafficLight").objectReferenceValue = null;
                        soHud.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                RebindVoidButton(canvasGo.transform, "Btn_Pause", pauseCtrl.TogglePause);
                RebindVoidButton(canvasGo.transform, "PausePanel/Btn_Resume", pauseCtrl.Resume);
                RebindVoidButton(canvasGo.transform, "PausePanel/Btn_Menu", pauseCtrl.ReturnToMenu);
                RebindVoidButton(canvasGo.transform, "PausePanel/Btn_MainMenu", pauseCtrl.ReturnToMenu);
            }

            // 7. Wire Route_Berlin_Dresden into RouteManager
            if (moved.TryGetValue("RouteManager", out var rmGo) && routeAsset != null)
            {
                var rm = rmGo.GetComponent<RouteManager>();
                if (rm != null)
                {
                    var soRm = new SerializedObject(rm);
                    var prop = soRm.FindProperty("route") ?? soRm.FindProperty("activeRoute");
                    if (prop != null) prop.objectReferenceValue = routeAsset;
                    soRm.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 8. Wire TrafficSpawner to the 10 km oncoming Autobahn spline
            if (moved.TryGetValue("TrafficSystem", out var tsGo))
            {
                var pool = tsGo.GetComponent<TrafficPool>();
                if (pool != null)
                {
                    var soPool = new SerializedObject(pool);
                    var fb = soPool.FindProperty("fallbackMaterial");
                    if (fb != null) fb.objectReferenceValue = null;
                    soPool.ApplyModifiedPropertiesWithoutUndo();
                }
                var spawner = tsGo.GetComponent<TrafficSpawner>();
                if (spawner != null)
                {
                    var soSp = new SerializedObject(spawner);
                    soSp.FindProperty("playerTransform").objectReferenceValue = bus.transform;
                    var lanesProp = soSp.FindProperty("lanes");
                    lanesProp.arraySize = 1;
                    lanesProp.GetArrayElementAtIndex(0).objectReferenceValue = oncomingLane;
                    soSp.FindProperty("targetActiveCount").intValue = 12;
                    soSp.FindProperty("minSpawnDistanceMeters").floatValue = 80f;
                    soSp.FindProperty("maxDespawnDistanceMeters").floatValue = 450f;
                    soSp.FindProperty("defaultCruiseSpeedMps").floatValue = 22f;
                    soSp.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 9. Add SplineGpsPolyline following the curved 10 km Autobahn
            var oldGps = GameObject.Find("Autobahn_GpsLine");
            if (oldGps != null) Object.DestroyImmediate(oldGps);
            var gpsGo = new GameObject("Autobahn_GpsLine", typeof(LineRenderer), typeof(SplineGpsPolyline));
            var lr = gpsGo.GetComponent<LineRenderer>();
            if (matGps != null) lr.sharedMaterial = matGps;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var gps = gpsGo.GetComponent<SplineGpsPolyline>();
            var soGps = new SerializedObject(gps);
            soGps.FindProperty("lanePath").objectReferenceValue = mainLane;
            soGps.FindProperty("sampleCount").intValue = 192;
            soGps.FindProperty("heightOffset").floatValue = 0.14f;
            soGps.FindProperty("width").floatValue = 0.22f;
            soGps.ApplyModifiedPropertiesWithoutUndo();
            int gpsPts = gps.RebuildPolyline();

            // 10. Position Main Camera cleanly behind Bus_C2
            if (moved.TryGetValue("Main Camera", out var camGo))
            {
                camGo.transform.position = bus.transform.position - bus.transform.forward * 14f + Vector3.up * 5.2f;
                camGo.transform.LookAt(bus.transform.position + bus.transform.forward * 8f + Vector3.up * 2.0f);
            }

            // 11. Populate roadside trees & starter streetlamps along the 10 km Autobahn
            var oldProps = GameObject.Find("Autobahn_RoadsideProps");
            if (oldProps != null) Object.DestroyImmediate(oldProps);
            int propCount = PopulateAutobahnProps(mainLane, roadLen, matBusBody, matGuardrail);

            // 12. Align Stop_Berlin_ZOB and Stop_Dresden_Hbf right beside the Autobahn spline
            AlignStop("Stop_Berlin_ZOB", mainLane, 55f);
            AlignStop("Stop_Dresden_Hbf", mainLane, roadLen - 60f);

            // 13. Tidy StatusStrip + wire Clickable Live Minimap Overlay
            if (moved.TryGetValue("TouchControlsCanvas", out var canvasTidy))
            {
                var strip = canvasTidy.transform.Find("StatusStrip") as RectTransform;
                if (strip != null)
                {
                    strip.sizeDelta = new Vector2(580f, 36f);
                    var tmp = strip.GetComponentInChildren<TMPro.TMP_Text>();
                    if (tmp != null) tmp.fontSize = 13f;
                }

                BuildLiveMinimapUI(canvasTidy, bus.transform, mainLane);
            }

            EditorSceneManager.MarkSceneDirty(wd);
            EditorSceneManager.SaveScene(wd);

            return $"BERLIN_DRESDEN_PLAYABLE roadLen={roadLen:F1}m busPos={bus.transform.position} gpsPts={gpsPts} props={propCount}";
        }

        private static void BuildLiveMinimapUI(GameObject canvasGo, Transform busTransform, SplineLanePath mainLane)
        {
            var oldMini = GameObject.Find("MinimapCamera");
            if (oldMini != null) Object.DestroyImmediate(oldMini);
            var oldCorner = canvasGo.transform.Find("LiveMinimapWidget");
            if (oldCorner != null) Object.DestroyImmediate(oldCorner.gameObject);
            var oldExpanded = canvasGo.transform.Find("ExpandedMinimapPanel");
            if (oldExpanded != null) Object.DestroyImmediate(oldExpanded.gameObject);

            // Top-down orthographic minimap camera
            var camGo = new GameObject("MinimapCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 110f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.14f, 0.19f, 1f);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 450f;
            cam.enabled = false;

            // Corner clickable minimap widget (top-right below RearMirrorWidget)
            var widgetGo = new GameObject("LiveMinimapWidget", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UIButton), typeof(LiveMinimapOverlay));
            widgetGo.transform.SetParent(canvasGo.transform, false);
            var wRt = widgetGo.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(1f, 1f);
            wRt.anchorMax = new Vector2(1f, 1f);
            wRt.pivot = new Vector2(1f, 1f);
            wRt.anchoredPosition = new Vector2(-18f, -210f);
            wRt.sizeDelta = new Vector2(196f, 166f);
            widgetGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.05f, 0.10f, 0.16f, 0.94f);
            var cornerBtn = widgetGo.GetComponent<UIButton>();

            var rawGo = new GameObject("MapSurface", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            rawGo.transform.SetParent(wRt, false);
            var rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(5f, 5f);
            rawRt.offsetMax = new Vector2(-5f, -22f);
            var cornerRaw = rawGo.GetComponent<UnityEngine.UI.RawImage>();
            cornerRaw.raycastTarget = false;

            // Small heading dot centered in corner minimap
            var dotGo = new GameObject("PlayerArrow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            dotGo.transform.SetParent(rawRt, false);
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(11f, 11f);
            var dotImg = dotGo.GetComponent<UnityEngine.UI.Image>();
            dotImg.color = new Color(0.18f, 0.95f, 0.48f, 1f);
            dotImg.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            lblGo.transform.SetParent(wRt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 1f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.pivot = new Vector2(0.5f, 1f);
            lblRt.anchoredPosition = new Vector2(0f, -2f);
            lblRt.sizeDelta = new Vector2(0f, 20f);
            var lblTmp = lblGo.GetComponent<TMPro.TextMeshProUGUI>();
            lblTmp.text = "LIVE MAP  [TAP]";
            lblTmp.fontSize = 12f;
            lblTmp.color = new Color(0.75f, 0.94f, 1f, 1f);
            lblTmp.alignment = TMPro.TextAlignmentOptions.Center;
            lblTmp.fontStyle = TMPro.FontStyles.Bold;
            lblTmp.raycastTarget = false;

            // Expanded clickable full-route map overlay (hidden until user clicks LiveMinimapWidget)
            var expGo = new GameObject("ExpandedMinimapPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            expGo.transform.SetParent(canvasGo.transform, false);
            var eRt = expGo.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.5f, 0.5f);
            eRt.anchorMax = new Vector2(0.5f, 0.5f);
            eRt.anchoredPosition = Vector2.zero;
            eRt.sizeDelta = new Vector2(1020f, 660f);
            expGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.96f);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            titleGo.transform.SetParent(eRt, false);
            var tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -14f);
            tRt.sizeDelta = new Vector2(880f, 38f);
            var tTmp = titleGo.GetComponent<TMPro.TextMeshProUGUI>();
            tTmp.text = "LIVE ROUTE MAP — BERLIN ZOB TO DRESDEN HBF (10.17 KM)";
            tTmp.fontSize = 24f;
            tTmp.color = Color.white;
            tTmp.alignment = TMPro.TextAlignmentOptions.Center;
            tTmp.fontStyle = TMPro.FontStyles.Bold;

            var expMapGo = new GameObject("ExpandedMapArea", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            expMapGo.transform.SetParent(eRt, false);
            var emRt = expMapGo.GetComponent<RectTransform>();
            emRt.anchorMin = new Vector2(0.5f, 0.5f);
            emRt.anchorMax = new Vector2(0.5f, 0.5f);
            emRt.anchoredPosition = new Vector2(0f, 10f);
            emRt.sizeDelta = new Vector2(860f, 460f);
            var expRaw = expMapGo.GetComponent<UnityEngine.UI.RawImage>();
            expRaw.color = new Color(0.85f, 0.92f, 1f, 0.9f);

            // Horizontal route progress line across expanded map
            var lineGo = new GameObject("RouteLine", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            lineGo.transform.SetParent(emRt, false);
            var lRt = lineGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0.5f);
            lRt.anchorMax = new Vector2(0.5f, 0.5f);
            lRt.sizeDelta = new Vector2(760f, 4f);
            lineGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.18f, 0.85f, 0.95f, 0.85f);

            var startPin = CreatePin("Pin_Berlin", emRt, new Color(0.24f, 0.62f, 1f, 1f), 18f, "BERLIN");
            var endPin = CreatePin("Pin_Dresden", emRt, new Color(1f, 0.45f, 0.25f, 1f), 18f, "DRESDEN");
            var playerPin = CreatePin("Pin_PlayerBus", emRt, new Color(0.16f, 0.96f, 0.48f, 1f), 22f, "YOU");

            var statsGo = new GameObject("RouteStats", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            statsGo.transform.SetParent(eRt, false);
            var sRt = statsGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(-80f, 26f);
            sRt.sizeDelta = new Vector2(720f, 36f);
            var statsTmp = statsGo.GetComponent<TMPro.TextMeshProUGUI>();
            statsTmp.text = "BERLIN ZOB -> DRESDEN HBF";
            statsTmp.fontSize = 18f;
            statsTmp.color = new Color(0.88f, 0.96f, 1f, 1f);
            statsTmp.alignment = TMPro.TextAlignmentOptions.Left;
            statsTmp.fontStyle = TMPro.FontStyles.Bold;

            var closeGo = new GameObject("Btn_CloseMap", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UIButton));
            closeGo.transform.SetParent(eRt, false);
            var cRt = closeGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0f);
            cRt.anchorMax = new Vector2(1f, 0f);
            cRt.pivot = new Vector2(1f, 0f);
            cRt.anchoredPosition = new Vector2(-24f, 18f);
            cRt.sizeDelta = new Vector2(160f, 48f);
            closeGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.75f, 0.24f, 0.22f, 1f);
            var cLblGo = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            cLblGo.transform.SetParent(cRt, false);
            var cLblRt = cLblGo.GetComponent<RectTransform>();
            cLblRt.anchorMin = Vector2.zero; cLblRt.anchorMax = Vector2.one;
            cLblRt.offsetMin = Vector2.zero; cLblRt.offsetMax = Vector2.zero;
            var cTmp = cLblGo.GetComponent<TMPro.TextMeshProUGUI>();
            cTmp.text = "CLOSE"; cTmp.fontSize = 18f; cTmp.color = Color.white;
            cTmp.alignment = TMPro.TextAlignmentOptions.Center; cTmp.fontStyle = TMPro.FontStyles.Bold;

            var overlay = widgetGo.GetComponent<LiveMinimapOverlay>();
            var so = new SerializedObject(overlay);
            so.FindProperty("targetBus").objectReferenceValue = busTransform;
            so.FindProperty("minimapCamera").objectReferenceValue = cam;
            so.FindProperty("cornerMapImage").objectReferenceValue = cornerRaw;
            so.FindProperty("cornerToggleButton").objectReferenceValue = cornerBtn;
            so.FindProperty("routeSpline").objectReferenceValue = mainLane;
            so.FindProperty("expandedPanel").objectReferenceValue = expGo;
            so.FindProperty("expandedMapImage").objectReferenceValue = expRaw;
            so.FindProperty("playerMarker").objectReferenceValue = playerPin;
            so.FindProperty("startPin").objectReferenceValue = startPin;
            so.FindProperty("endPin").objectReferenceValue = endPin;
            so.FindProperty("routeStatsText").objectReferenceValue = statsTmp;
            so.FindProperty("closeButton").objectReferenceValue = closeGo.GetComponent<UIButton>();
            so.ApplyModifiedPropertiesWithoutUndo();

            expGo.SetActive(false);
        }

        private static RectTransform CreatePin(string name, Transform parent, Color col, float sz, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(sz, sz);
            go.GetComponent<UnityEngine.UI.Image>().color = col;

            var lGo = new GameObject("Lbl", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            lGo.transform.SetParent(rt, false);
            var lRt = lGo.GetComponent<RectTransform>();
            lRt.anchoredPosition = new Vector2(0f, sz * 0.5f + 12f);
            lRt.sizeDelta = new Vector2(110f, 22f);
            var tmp = lGo.GetComponent<TMPro.TextMeshProUGUI>();
            tmp.text = label; tmp.fontSize = 13f; tmp.color = Color.white;
            tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.fontStyle = TMPro.FontStyles.Bold;
            return rt;
        }

        private static void AlignStop(string name, SplineLanePath lane, float dist)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            lane.EvaluateAtDistance(dist, out Vector3 p, out Vector3 fwd, out Vector3 up);
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            go.transform.position = p + right * 3.2f + Vector3.up * 0.08f;
            go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }

        private static void AssignTransformRef(Component comp, Transform target, string primary, string fallback)
        {
            if (comp == null) return;
            var so = new SerializedObject(comp);
            var prop = so.FindProperty(primary) ?? so.FindProperty(fallback);
            if (prop != null)
            {
                prop.objectReferenceValue = target;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnableChildRenderer(Transform parent, string childName, Material mat)
        {
            var tr = parent.Find(childName);
            if (tr == null) return;
            var mr = tr.GetComponent<MeshRenderer>();
            if (mr == null) return;
            mr.enabled = true;
            if (mat != null) mr.sharedMaterial = mat;
        }

        private static void RebindVoidButton(Transform root, string path, UnityEngine.Events.UnityAction action)
        {
            var tr = root.Find(path);
            if (tr == null) return;
            var btn = tr.GetComponent<UIButton>();
            if (btn == null) return;
            while (btn.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, 0);
            }
            UnityEventTools.AddVoidPersistentListener(btn.onClick, action);
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name) return roots[i];
            }
            return null;
        }

        private static void BuildTerrainRibbon(SplineLanePath lane, float roadLen, Material matGround)
        {
            const int slices = 220;
            float[] offsets = { -280f, -7.2f, 7.2f, 280f };
            float[] dropY = { -3.5f, -0.14f, -0.14f, -3.5f };

            int vertsPerRow = offsets.Length;
            var verts = new Vector3[(slices + 1) * vertsPerRow];
            var uvs = new Vector2[verts.Length];
            var tris = new int[slices * (vertsPerRow - 1) * 6];

            for (int i = 0; i <= slices; i++)
            {
                float d = (i / (float)slices) * roadLen;
                lane.EvaluateAtDistance(d, out Vector3 p, out Vector3 fwd, out _);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float vCoord = d / 35f;

                for (int j = 0; j < vertsPerRow; j++)
                {
                    int idx = i * vertsPerRow + j;
                    verts[idx] = p + right * offsets[j] + Vector3.up * dropY[j];
                    uvs[idx] = new Vector2(offsets[j] / 35f, vCoord);
                }
            }

            int ti = 0;
            for (int i = 0; i < slices; i++)
            {
                for (int j = 0; j < vertsPerRow - 1; j++)
                {
                    int a = i * vertsPerRow + j;
                    int b = a + 1;
                    int c = a + vertsPerRow;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new UMesh { name = "Mesh_BerlinDresden_Terrain" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string dir = Path.GetDirectoryName(TerrainMeshPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (AssetDatabase.LoadAssetAtPath<UMesh>(TerrainMeshPath) != null)
            {
                AssetDatabase.DeleteAsset(TerrainMeshPath);
            }
            AssetDatabase.CreateAsset(mesh, TerrainMeshPath);

            var go = new GameObject("Autobahn_Terrain", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            if (matGround != null) mr.sharedMaterial = matGround;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static SplineLanePath BuildOncomingLane(SplineLanePath mainLane, float roadLen)
        {
            var go = new GameObject("Autobahn_OncomingLane", typeof(SplineContainer), typeof(SplineLanePath));
            var sc = go.GetComponent<SplineContainer>();
            var spline = new Spline();
            const int knots = 64;
            for (int i = knots; i >= 0; i--)
            {
                float d = (i / (float)knots) * roadLen;
                mainLane.EvaluateAtDistance(d, out Vector3 p, out Vector3 fwd, out _);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 pos = p - right * 3.4f;
                spline.Add(new BezierKnot(new float3(pos.x, pos.y, pos.z)), TangentMode.AutoSmooth);
            }
            sc.Splines = new[] { spline };

            var lane = go.GetComponent<SplineLanePath>();
            lane.RefreshCache();
            return lane;
        }

        private static int PopulateAutobahnProps(SplineLanePath mainLane, float roadLen, Material matLit, Material matMetal)
        {
            var root = new GameObject("Autobahn_RoadsideProps");
            var rng = new System.Random(1019);

            var matBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_TreeBark.mat");
            var matPine = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_PineFoliage.mat");
            var matLeaf = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BroadleafFoliage.mat");
            var pineMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Tree_Pine.asset");
            var leafMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Tree_Broadleaf.asset");
            var roofMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Roof_Gable.asset");
            var facadeMats = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BuildingFacade.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BuildingFacadeWarm.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BuildingFacadeCool.mat")
            };
            var roofMats = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BuildingRoof.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_BuildingRoofClay.mat")
            };

            int count = 0;
            // Dense European pine/oak forests framing BOTH sides of the Autobahn
            for (float d = 8f; d < roadLen - 16f; d += (d < 1200f ? 12f : 36f))
            {
                mainLane.EvaluateAtDistance(d, out Vector3 p, out Vector3 fwd, out _);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    float side = sideIdx == 0 ? -1f : 1f;
                    int rows = d < 900f ? 3 : 2;
                    for (int r = 0; r < rows; r++)
                    {
                        float lat = side * (9.8f + r * 11.5f + (float)rng.NextDouble() * 8.5f);
                        Vector3 tp = p + right * lat + Vector3.up * -0.25f;
                        float scale = 0.85f + (float)rng.NextDouble() * 0.82f;
                        float yaw = (float)rng.NextDouble() * 360f;
                        bool isPine = (count % 3 != 0);

                        EnvironmentPropBuilder.SpawnTree(root.transform, $"Tree_{count:D3}", tp, yaw, scale, isPine,
                            matBark, isPine ? matPine : matLeaf, isPine ? pineMesh : leafMesh);
                        count++;
                    }
                }
            }

            // Scenic European village / suburban apartment clusters closer to the Autobahn
            float[] townCenters = { 65f, 155f, 260f, 390f, 1400f, 3200f, 5200f, 7500f, 9850f };
            for (int t = 0; t < townCenters.Length; t++)
            {
                float dBase = townCenters[t];
                for (int b = 0; b < 4; b++)
                {
                    float d = Mathf.Clamp(dBase + b * 22f, 15f, roadLen - 25f);
                    mainLane.EvaluateAtDistance(d, out Vector3 p, out Vector3 fwd, out _);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    bool rightSide = (b % 2 == 0);
                    float side = rightSide ? 1f : -1f;
                    float lat = side * (22f + (float)rng.NextDouble() * 12f);
                    float w = 13f + (float)rng.NextDouble() * 10f;
                    float h = 9f + (float)rng.NextDouble() * 11f;
                    float dep = 14f + (float)rng.NextDouble() * 12f;

                    var bldg = new GameObject($"TownBuilding_{t}_{b}");
                    bldg.transform.SetParent(root.transform, false);
                    bldg.transform.position = p + right * lat + Vector3.up * -0.4f;
                    bldg.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.name = "Facade";
                    wall.transform.SetParent(bldg.transform, false);
                    wall.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
                    wall.transform.localScale = new Vector3(w, h, dep);
                    wall.GetComponent<MeshRenderer>().sharedMaterial = facadeMats[(t + b) % facadeMats.Length];
                    Object.DestroyImmediate(wall.GetComponent<Collider>());

                    if (roofMesh != null)
                    {
                        var roof = new GameObject("Roof", typeof(MeshFilter), typeof(MeshRenderer));
                        roof.transform.SetParent(bldg.transform, false);
                        roof.transform.localPosition = new Vector3(0f, h, 0f);
                        roof.transform.localScale = new Vector3(w, 3.9f + (float)rng.NextDouble() * 1.2f, dep);
                        roof.GetComponent<MeshFilter>().sharedMesh = roofMesh;
                        roof.GetComponent<MeshRenderer>().sharedMaterial = roofMats[(t + b) % roofMats.Length];
                    }
                    count++;
                }
            }

            for (int i = 0; i < 8; i++)
            {
                float d = 15f + i * 55f;
                mainLane.EvaluateAtDistance(d, out Vector3 p, out Vector3 fwd, out _);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    float side = sideIdx == 0 ? -1f : 1f;
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pole.name = $"Lamp_{i}_{sideIdx}";
                    pole.transform.SetParent(root.transform, false);
                    pole.transform.position = p + right * (side * 7.6f) + Vector3.up * 3.8f;
                    pole.transform.localScale = new Vector3(0.18f, 3.8f, 0.18f);
                    var pMr = pole.GetComponent<MeshRenderer>();
                    if (matMetal != null) pMr.sharedMaterial = matMetal;
                    Object.DestroyImmediate(pole.GetComponent<Collider>());
                    count++;
                }
            }

            return count;
        }

        private static void ApplyColor(GameObject go, Material mat, Color c, MaterialPropertyBlock mpb)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(mpb);
        }
    }
}
