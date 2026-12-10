namespace RogueAI
{
    /// <summary>
    /// Sectors: the lab is sector 1. The factory brief fills this in; until then the open
    /// exit door only calls EnterFactory when story.factoryAvailable is true, and nothing happens.
    /// </summary>
    public static class Sectors
    {
        /// <summary>Called by the open exit door when the factory is available. Empty for now.</summary>
        public static void EnterFactory()
        {
        }
    }
}
