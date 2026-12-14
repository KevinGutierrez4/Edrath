namespace Edrath.Character
{
    // Presentation only. Ownership, defense and upgrades remain in InventorySession.
    public static class WardrobeEquipment
    {
        public static string GarmentForArmor(string armor)=>"";
        public static CharacterIdentity Resolve(CharacterIdentity original,string armor)=>original.Copy();
    }
}
