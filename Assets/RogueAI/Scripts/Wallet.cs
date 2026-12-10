using UnityEngine;

namespace RogueAI
{
    /// <summary>Banked scrap. Only scrap delivered to the dock ends up here.</summary>
    public class Wallet : MonoBehaviour
    {
        public static Wallet Instance { get; private set; }

        static string Key => Sectors.Key("rogueai.scrap"); // per sector (1.3)

        public int Scrap { get; private set; }

        void Awake()
        {
            Instance = this;
            Scrap = PlayerPrefs.GetInt(Key, 0);
        }

        public void Add(int amount)
        {
            Scrap += amount;
            Save();
        }

        public bool TrySpend(int amount)
        {
            if (amount > Scrap) return false;
            Scrap -= amount;
            Save();
            return true;
        }

        public void ResetAll()
        {
            Scrap = 0;
            Save();
        }

        void Save()
        {
            PlayerPrefs.SetInt(Key, Scrap);
            PlayerPrefs.Save();
        }
    }
}
