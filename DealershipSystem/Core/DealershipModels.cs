using System.Collections.Generic;
using SDG.Unturned;
using UnityEngine;

namespace AtelierClothingClient.DealershipSystem.Core
{
    public class VehicleColorVariantDto
    {
        public ushort VehicleId;
        public string ColorHex;
        public string Name;
    }

    public class ColorSwatchOption
    {
        public string Label;
        public string ColorHex;
        public Color32 SwatchColor;
        public ushort VariantVehicleId;
        public bool IsReset;
    }

    public class ShowroomVehicleDto
    {
        public uint InstanceId;
        public ushort VehicleId;
        public string Name;
        public string Category;
        public decimal Price;
        public bool HasServerPrice;
        public float MaxSpeedKmh;
        public ushort FuelMax;
        public byte SeatCount;
        public byte TrunkCols;
        public byte TrunkRows;
        public Vector3 Position;
        public InteractableVehicle LiveVehicle;
        public readonly List<VehicleColorVariantDto> Variants = new List<VehicleColorVariantDto>();
    }
}