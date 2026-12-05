using System;
using System.Collections.Generic;
using System.IO;
using AtelierClothingClient.DealershipSystem.Core;
using AtelierClothingClient.MapSystem.Core;
using AtelierClothingClient.RPSystem.Bank;
using AtelierClothingClient.RPSystem.Character;
using AtelierClothingClient.RPSystem.HUD;
using AtelierClothingClient.RPSystem.Identity;
using SDG.Framework.Modules;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient
{
    public enum ClothingCategory
    {
        All = 0, Hat = 1, Glasses = 2, Mask = 3, Shirt = 4, Pants = 5, Vest = 6, Backpack = 7
    }

    public class ShopItemDto
    {
        public ushort ItemId;
        public string Name;
        public ClothingCategory Category;
        public int Price;
        public bool RequiresLicense;
        public string ImageUrl;
    }

    public class ModuleEntry : IModuleNexus
    {
        private GameObject controllerObj;

        public static void LogDebug(string msg)
        {
            try
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                Logs.printLine(line);
                string dir = Path.Combine(Application.dataPath, "..", "Logs");
                if (Directory.Exists(dir))
                    File.AppendAllText(Path.Combine(dir, "AtelierDebug.txt"), line + Environment.NewLine);
            }
            catch { }
        }

        public void initialize()
        {
            if (Dedicator.isStandaloneDedicatedServer) return;

            controllerObj = new GameObject("_AtelierClothingClientController");
            UnityEngine.Object.DontDestroyOnLoad(controllerObj);
            controllerObj.AddComponent<AtelierShopClientController>();
            controllerObj.AddComponent<MapClientController>();
            controllerObj.AddComponent<DealershipClientController>();
            controllerObj.AddComponent<RpHudClientController>();
            controllerObj.AddComponent<BankClientController>();
            controllerObj.AddComponent<CharCreatorClientController>();
            controllerObj.AddComponent<IdentityClientController>();
            LogDebug("Tum Client UI kontrolculeri baslatildi.");
        }

        public void shutdown()
        {
            if (controllerObj != null)
            {
                UnityEngine.Object.Destroy(controllerObj);
                controllerObj = null;
            }
        }
    }

    public partial class AtelierShopClientController : MonoBehaviour
    {
        public static bool IsShopSessionActive { get; private set; }

        private readonly List<ShopItemDto> catalog = new List<ShopItemDto>();
        private readonly List<ShopItemDto> mannequinItems = new List<ShopItemDto>();
        private readonly Dictionary<ClothingCategory, ShopItemDto> previewOutfit = new Dictionary<ClothingCategory, ShopItemDto>();
        private readonly Dictionary<ushort, Sprite> iconCache = new Dictionary<ushort, Sprite>();

        private bool isBridgeReady = false;
        private bool isSessionActive = false;
        private bool isAdmin = false;
        private bool hasLicense = false;
        private decimal playerBalance = 0;
        private string currencySymbol = "$";
        private int comboMinItems = 3;
        private int comboDiscountPct = 10;
        private int mannequinDiscountPct = 15;

        private void Awake()
        {
            InitReflectionCache();
        }

        private void OnEnable()
        {
            Camera.onPreCull += OnCameraPreCull;
            Application.onBeforeRender += OnBeforeRender;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            Application.onBeforeRender -= OnBeforeRender;
            DestroyAllWorldMarkers();
            RestoreHiddenOtherPlayers();
            IsShopSessionActive = false;
        }

        private void Update()
        {
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.look == null)
            {
                if (isSessionActive) EndSession(false);
                ResetBridgeState();
                ResetPromptBridgeState();
                DestroyAllWorldMarkers();
                clientMarkers.Clear();
                DestroyLocalMannequinPrompt();
                return;
            }

            UpdateMarkerBridgeSync();
            UpdateWorldMarkers(localPlayer);

            if (bridgeS2C == null || effectRootObj == null || !effectRootObj.activeInHierarchy)
            {
                if (isSessionActive) EndSession(true);
                if (isBridgeReady) ResetBridgeState();

                if (Time.unscaledTime >= nextBridgeScanAt)
                {
                    nextBridgeScanAt = Time.unscaledTime + 0.12f;
                    TryAttachToEffectBridge();
                }

                UpdateInteractionPrompt(localPlayer);
                return;
            }

            SetPromptBannerState(false, null);
            DrainIncomingMessages();

            if (!isSessionActive) return;

            if (GetKeyDown(KeyCode.Escape))
            {
                RequestCloseShop();
                return;
            }

            SetGameCursorShown(true);
            SetPlayerLookAngles(localPlayer.look, savedYaw, 90f);
            UpdateToastTimer();
            UpdateCameraInput(localPlayer);
        }

        private void LateUpdate()
        {
            if (!isSessionActive) return;

            SetGameCursorShown(true);
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer != null && localPlayer.look != null)
                SetPlayerLookAngles(localPlayer.look, savedYaw, 90f);

            Camera mainCam = GetTargetCamera();
            if (mainCam != null) ApplyCameraTransform(mainCam);
        }

        private void OnBeforeRender()
        {
            if (!isSessionActive) return;
            Camera mainCam = GetTargetCamera();
            if (mainCam != null) ApplyCameraTransform(mainCam);
        }

        private void OnCameraPreCull(Camera cam)
        {
            if (!isSessionActive) return;
            Player localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.look == null) return;

            Camera mainCam = GetTargetCamera();
            Camera charCam = localPlayer.look.characterCamera;
            if (cam == mainCam || cam == Camera.main || (charCam != null && cam == charCam))
                ApplyCameraTransform(cam);
        }
    }
}