using System.Collections.Generic;

namespace AtelierClothingClient.RPSystem.Character
{
    public class CharCreatorSessionData
    {
        public string FirstName = "Ahmet";
        public string LastName = "Demir";
        public int Age = 24;
        public byte FaceId;
        public byte HairId = 1;
        public byte BeardId;
        public string SkinHex = "#E0B28F";
        public string HairHex = "#211915";

        public int MaxFace = 16;
        public int MaxHair = 16;
        public int MaxBeard = 8;
        public bool IsGold;
        public ushort StarterShirtId;
        public ushort StarterPantsId;

        public readonly List<string> SkinPalette = new List<string>();
        public readonly List<string> HairPalette = new List<string>();
    }
}