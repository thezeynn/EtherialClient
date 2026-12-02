using System.Collections.Generic;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.Core
{
    public class MapBlipData
    {
        public string Id;
        public string IconKey;
        public string Title;
        public string Category;
        public string SecurityTag;
        public string Status;
        public string Description;
        public Vector2 WorldPos;
        public string BadgeLabel;
        public int LayerBit;
        public Color AccentColor;
    }

    public class MapCityLabelData
    {
        public string Name;
        public Vector2 WorldPos;
    }

    public class MapZoneData
    {
        public string Name;
        public string ColorType;
        public float RadiusMeters;
        public Vector2 WorldPos;
        public Color FillColor;
    }

    public class RoadNode
    {
        public int Id;
        public int RoadId;
        public int SeqIndex;
        public int ComponentId = -1;
        public bool IsEndpoint;
        public bool IsObjectRoad;
        public bool IsBridge;
        public Vector2 Pos;
        public readonly List<RoadEdge> Edges = new List<RoadEdge>();
    }

    public struct RoadEdge
    {
        public int TargetId;
        public float Cost;
        public int EdgeId;
    }

    public struct UndirectedEdge
    {
        public int EdgeId;
        public int NodeA;
        public int NodeB;
        public bool IsBridge;
    }

    public static class MapIconHelper
    {
        public static readonly string[] ValidIconKeys =
        {
            "ucak", "polis", "hastane", "belediye", "banka", "galeri", "benzin", "kargo", "maden", "illegal"
        };

        public static string NormalizeIconKey(string raw, string category = "", string title = "")
        {
            string k = (raw ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < ValidIconKeys.Length; i++)
                if (k == ValidIconKeys[i]) return k;

            if (k.Contains("ucak") || k.Contains("uçak") || k.Contains("hava") || k.Contains("plane") || k.Contains("air")) return "ucak";
            if (k.Contains("polis") || k.Contains("pd") || k.Contains("karakol")) return "polis";
            if (k.Contains("hastane") || k.Contains("ems") || k.Contains("saglik") || k.Contains("sağlık")) return "hastane";
            if (k.Contains("belediye") || k.Contains("adliye") || k.Contains("bld")) return "belediye";
            if (k.Contains("bank") || k.Contains("para")) return "banka";
            if (k.Contains("galeri") || k.Contains("arac") || k.Contains("araç") || k.Contains("car")) return "galeri";
            if (k.Contains("benzin") || k.Contains("tamir") || k.Contains("gas")) return "benzin";
            if (k.Contains("kargo") || k.Contains("lojistik") || k.Contains("cargo")) return "kargo";
            if (k.Contains("maden") || k.Contains("mine")) return "maden";
            if (k.Contains("illegal") || k.Contains("kara") || k.Contains("cete") || k.Contains("çete") || k.Contains("gang")) return "illegal";

            string fallback = $"{title} {category}".ToLowerInvariant();
            if (fallback.Contains("police") || fallback.Contains("polis")) return "polis";
            if (fallback.Contains("hospital") || fallback.Contains("ems") || fallback.Contains("hastane")) return "hastane";
            if (fallback.Contains("city") || fallback.Contains("belediye")) return "belediye";
            if (fallback.Contains("bank")) return "banka";
            if (fallback.Contains("galeri") || fallback.Contains("car")) return "galeri";
            if (fallback.Contains("gas") || fallback.Contains("benzin")) return "benzin";
            if (fallback.Contains("cargo") || fallback.Contains("kargo")) return "kargo";
            if (fallback.Contains("mine") || fallback.Contains("maden")) return "maden";
            if (fallback.Contains("illegal") || fallback.Contains("gang") || fallback.Contains("black")) return "illegal";
            return "polis";
        }

        public static void GetDefaultsForIcon(
            string iconKey,
            out string category,
            out string security,
            out string badge,
            out int layerBit,
            out Color accentColor)
        {
            switch (iconKey)
            {
                case "ucak":
                    category = "TİCARET"; security = "HAVALİMANI"; badge = "UÇAK"; layerBit = 2;
                    accentColor = new Color(0.22f, 0.72f, 0.96f, 1f); return;
                case "polis":
                    category = "DEVLET KURUMU"; security = "GÜVENLİ"; badge = "POLİS"; layerBit = 1;
                    accentColor = new Color(0.20f, 0.52f, 0.96f, 1f); return;
                case "hastane":
                    category = "DEVLET KURUMU"; security = "GÜVENLİ"; badge = "EMS"; layerBit = 1;
                    accentColor = new Color(0.18f, 0.78f, 0.46f, 1f); return;
                case "belediye":
                    category = "DEVLET KURUMU"; security = "GÜVENLİ"; badge = "BELEDİYE"; layerBit = 1;
                    accentColor = new Color(0.32f, 0.65f, 0.95f, 1f); return;
                case "banka":
                    category = "TİCARET"; security = "ORTA RİSK"; badge = "BANKA"; layerBit = 2;
                    accentColor = new Color(0.92f, 0.70f, 0.18f, 1f); return;
                case "galeri":
                    category = "TİCARET"; security = "GÜVENLİ"; badge = "GALERİ"; layerBit = 2;
                    accentColor = new Color(0.16f, 0.74f, 0.80f, 1f); return;
                case "benzin":
                    category = "TİCARET"; security = "NORMAL"; badge = "BENZİN"; layerBit = 2;
                    accentColor = new Color(0.92f, 0.50f, 0.16f, 1f); return;
                case "kargo":
                    category = "MESLEK"; security = "GÜVENLİ"; badge = "KARGO"; layerBit = 4;
                    accentColor = new Color(0.75f, 0.62f, 0.25f, 1f); return;
                case "maden":
                    category = "MESLEK"; security = "NORMAL"; badge = "MADEN"; layerBit = 4;
                    accentColor = new Color(0.65f, 0.54f, 0.36f, 1f); return;
                case "illegal":
                    category = "İLLEGAL"; security = "YÜKSEK RİSK"; badge = "İLLEGAL"; layerBit = 8;
                    accentColor = new Color(0.92f, 0.22f, 0.28f, 1f); return;
                default:
                    category = "DEVLET KURUMU"; security = "GÜVENLİ"; badge = "BLİP"; layerBit = 1;
                    accentColor = new Color(0.14f, 0.68f, 0.88f, 1f); return;
            }
        }

        public static string NormalizeZoneColor(string raw, out Color fillColor)
        {
            string c = (raw ?? "").Trim().ToLowerInvariant();
            if (c.Contains("kirmizi") || c.Contains("kırmızı") || c.Contains("red") || c.Contains("tehlike"))
            {
                fillColor = new Color(0.95f, 0.18f, 0.22f, 0.18f);
                return "kirmizi";
            }
            if (c.Contains("sari") || c.Contains("sarı") || c.Contains("yellow") || c.Contains("orta"))
            {
                fillColor = new Color(0.95f, 0.74f, 0.15f, 0.17f);
                return "sari";
            }
            fillColor = new Color(0.15f, 0.85f, 0.42f, 0.16f);
            return "yesil";
        }
    }
}