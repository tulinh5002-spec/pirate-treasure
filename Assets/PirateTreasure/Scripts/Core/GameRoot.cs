using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PirateTreasure
{
    public enum GameState { Start, Login, Menu, Intro, Playing, Paused, Dialogue, LifeLost, LevelClear, GameOver, Victory }

    // Điểm khởi đầu của game: chỉ cần 1 object có script này trong scene.
    // Tự tạo camera, ánh sáng, giao diện, âm thanh và điều khiển toàn bộ luồng màn hình.
    public partial class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }
        public GameState State { get; private set; }
        public bool Playing => State == GameState.Playing;
        public bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        Camera cam; CameraFollow follow;
        CanvasScaler scaler;
        RectTransform canvasRoot, screenRoot, hudRoot, topRoot;
        Transform world;
        LevelRuntime level;
        Hud hud;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (!TouchInput.Web) Application.targetFrameRate = 60;   // trình duyệt tự giữ nhịp khung hình
            if (TouchInput.Mobile) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Session.LoadSettings();
            Session.ApplyDisplay();
            SetupCamera();
            SetupLight();
            SetupUI();
            Audio.Create(gameObject);
            world = new GameObject("World").transform;
        }

        void Start() { ShowStart(); }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; cam = go.AddComponent<Camera>(); }
            cam.orthographic = true; cam.orthographicSize = 6.2f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.04f, 0.06f);
            cam.transform.position = new Vector3(0, 0, -10);
            follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        }

        // URP 2D cần một Global Light 2D, nếu không sprite sẽ tối đen. Tạo bằng reflection để không phụ thuộc gói URP.
        void SetupLight()
        {
            var t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (t == null) return;
            foreach (var l in FindObjectsByType(t, FindObjectsSortMode.None))
            {
                var p = t.GetProperty("lightType");
                if (p != null && p.GetValue(l).ToString() == "Global") return;
            }
            var go = new GameObject("Global Light 2D (auto)");
            var light = go.AddComponent(t);
            var lt = t.GetProperty("lightType");
            if (lt != null && lt.CanWrite) lt.SetValue(light, Enum.Parse(lt.PropertyType, "Global"));
            var it = t.GetProperty("intensity"); if (it != null && it.CanWrite) it.SetValue(light, 1f);
        }

        void SetupUI()
        {
            var cgo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); scaler = sc;
            canvasRoot = (RectTransform)cgo.transform;
            hudRoot = UI.Rect("HUD", canvasRoot).Fill();
            screenRoot = UI.Rect("Screens", canvasRoot).Fill();
            topRoot = UI.Rect("Top", canvasRoot).Fill();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>();
            }
        }

        // Khung 1920x1080 luôn nằm trọn trong màn hình, kể cả điện thoại dài hay iPad
        void FitCanvas() { var r = canvasRoot.rect; scaler.matchWidthOrHeight = r.width * 1080f >= r.height * 1920f ? 1f : 0f; }

        // có cuộc gọi hoặc chuyển sang app khác: tự tạm dừng
        void OnApplicationPause(bool paused) { if (paused && TouchInput.Mobile && Playing) ShowPause(); }

        // ---------- vòng lặp ----------
        void Update()
        {
            FitCanvas(); TouchInput.DetectTouch();
            var kb = Keyboard.current;
            if (State == GameState.Playing)
            {
                Session.LevelTime += Time.deltaTime; Session.PlayTime += Time.deltaTime;
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ShowPause();
                else if (kb != null && kb.mKey.wasPressedThisFrame) ShowBigMap();
            }
            else if (State == GameState.Paused && kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) && !subScreenOpen) Resume();
            UpdateScreens();
        }

        void SetState(GameState s)
        {
            State = s;
            Time.timeScale = (s == GameState.Playing || s == GameState.LevelClear || s == GameState.Victory) ? 1f : 0f;
            if (s == GameState.Start || s == GameState.Login || s == GameState.Menu) Time.timeScale = 1f;
            if (level != null && level.Player != null) level.Player.Freeze(s != GameState.Playing);
        }

        void ClearScreens()
        {
            for (int i = screenRoot.childCount - 1; i >= 0; i--) Destroy(screenRoot.GetChild(i).gameObject);
            subScreenOpen = false;
            screenUpdate = null;   // dừng xử lý của màn hình cũ (tránh hồi sinh lặp lại mỗi khung hình)
        }

        // ---------- màn chơi ----------
        public void StartLevel(int lv)
        {
            SaveUnfinished();
            UnloadLevel();
            Session.Equip();
            Session.Level = lv; recorded = false;
            level = LevelRuntime.Build(lv, world);
            if (level == null) { ShowMainMenu(); return; }
            follow.target = level.Player.transform; follow.mapSize = level.Size; follow.Snap();
            cam.backgroundColor = level.Data.theme == "cave" ? new Color(0.06f, 0.05f, 0.07f) : new Color(0.08f, 0.2f, 0.32f);
            hud = new Hud(hudRoot, level);
            Audio.PlayMusic(lv == 1 ? Music.Island : lv == 2 ? Music.Cave : lv == 3 ? Music.Fort : Music.Skull);
            ShowIntro();
        }

        bool recorded = true;   // lượt chơi hiện tại đã ghi vào lịch sử chưa
        void Record(string result, int stars) { if (recorded) return; recorded = true; Session.AddHistory(result, stars); }
        // thoát hoặc chơi lại giữa chừng thì ghi là bỏ dở
        void SaveUnfinished() { if (level != null && Session.LevelTime > 1f) Record("quit", 0); recorded = true; }

        public void UnloadLevel()
        {
            if (hud != null) { hud.Destroy(); hud = null; }
            // tắt ngay (Destroy chỉ có tác dụng ở cuối khung hình) để màn cũ không lẫn vào màn mới
            for (int i = world.childCount - 1; i >= 0; i--) { var old = world.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            foreach (var b in FindObjectsByType<Bullet>(FindObjectsSortMode.None)) Destroy(b.gameObject);
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            level = null; follow.target = null;
            Interactable.All.Clear();
        }

        public void BeginPlay() { TouchInput.Clear(); ClearScreens(); SetState(GameState.Playing); }

        public void Resume() { TouchInput.Clear(); ClearScreens(); SetState(GameState.Playing); }

        public void PlayerDied(bool fell)
        {
            if (State != GameState.Playing) return;
            Session.Lives--; Session.LivesLostThisLevel++;
            Session.AddScore(-50);
            if (Session.Lives <= 0) { StartCoroutine(After(1.0f, GameOver)); SetState(GameState.LifeLost); return; }
            ShowLifeLost();
        }

        public void RespawnPlayer()
        {
            if (level == null || State != GameState.LifeLost) return;
            level.Player.Respawn(level.RespawnPoint);
            follow.Snap();
            BeginPlay();
        }

        public void RestartFromCheckpoint()
        {
            if (level == null) return;
            level.Player.Respawn(level.RespawnPoint); follow.Snap(); BeginPlay();
        }

        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.LevelClear);
            Session.AddScore(100);
            var p = Session.Profile; int lv = Session.Level;
            p.unlocked = Mathf.Max(p.unlocked, Mathf.Min(Session.LevelCount, lv + 1));
            int stars = Session.LivesLostThisLevel == 0 ? 3 : Session.LivesLostThisLevel == 1 ? 2 : 1;
            p.stars[lv] = Mathf.Max(p.stars[lv], stars);
            p.bestScore[lv] = Mathf.Max(p.bestScore[lv], Session.Score);
            p.highScore = Mathf.Max(p.highScore, Session.Score);
            Record("win", stars); Session.SaveProfile();
            Audio.Play(Sfx.LevelClear);
            StartCoroutine(After(1.2f, () => ShowLevelClear(stars)));
        }

        public void NextLevel()
        {
            Session.Level = Mathf.Min(Session.LevelCount, Session.Level + 1);
            Session.BeginLevel(); Session.Gear = new Bag();   // đồ chỉ dùng cho một màn
            StartLevel(Session.Level);
        }

        public void RestartLevel() { Session.RestartLevel(); StartLevel(Session.Level); }

        public void Victory()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Victory);
            Session.AddScore(100);
            var p = Session.Profile;
            bool record = Session.Score > p.highScore;
            p.highScore = Mathf.Max(p.highScore, Session.Score); p.finished = true;
            int stars = Session.LivesLostThisLevel == 0 ? 3 : Session.LivesLostThisLevel == 1 ? 2 : 1;
            p.stars[4] = Mathf.Max(p.stars[4], stars); p.bestScore[4] = Mathf.Max(p.bestScore[4], Session.Score);
            Record("win", stars); Session.SaveProfile();
            Audio.PlayMusic(Music.None); Audio.Play(Sfx.Victory);
            StartCoroutine(After(0.25f, () => ShowVictory(record, stars)));   // vừa kịp thấy nắp rương bật ra
        }

        void GameOver()
        {
            SetState(GameState.GameOver);
            Record("lose", 0);
            var p = Session.Profile; p.highScore = Mathf.Max(p.highScore, Session.Score);
            p.unlocked = 1;   // hết mạng: khóa lại các màn sau, phải chơi lại từ màn 1 (điểm cao, sao, vàng và lịch sử vẫn giữ)
            Session.SaveProfile();
            Audio.PlayMusic(Music.None); Audio.Play(Sfx.GameOver);
            ShowGameOver();
        }

        public void ToMainMenu() { SaveUnfinished(); UnloadLevel(); ShowMainMenu(); }

        IEnumerator After(float s, Action a) { yield return new WaitForSecondsRealtime(s); a(); }

        // ---------- thông báo ----------
        public void Toast(string msg) { hud?.Toast(msg); }
        public void HudPulse(string type) { hud?.Pulse(type); }

        void LateUpdate() { if (hud != null && level != null) hud.Update(cam, canvasRoot, State == GameState.Playing); }
    }
}
