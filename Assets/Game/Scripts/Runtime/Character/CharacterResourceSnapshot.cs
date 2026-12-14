using System;
using System.IO;
namespace Edrath.Character
{
    [Serializable] public sealed class CharacterResourceSnapshot
    {
        public long nextRestUtc;
        public float health, stamina, mana, staminaDelay, manaDelay;
        public void Validate()
        {
            Number(health, 1); Number(stamina, 1); Number(mana, 1);
            Number(staminaDelay, 3600); Number(manaDelay, 3600);
        }
        static void Number(float value,float maximum)
        {if(!float.IsFinite(value)||value<0||value>maximum)throw new InvalidDataException("Invalid resource snapshot.");}
    }
}
