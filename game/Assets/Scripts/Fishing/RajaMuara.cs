namespace Shop
{
    /// <summary>
    /// Raja Muara's part of the post-game, as rules of the fishing journal (<see cref="Catches"/>) and the world: whether
    /// Arlo tells a memory of Daniel now. He tells five, one a day, while Satria fishes awake beside him.
    /// </summary>
    public static class RajaMuara
    {
        public const int MemoryCount = 5;

        /// <summary>Arlo tells the next memory: in the post-game, with him here and Satria awake, once a day, till all are told.</summary>
        public static bool MemoryDue(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && arloHere && !dozing && Catches.Told < MemoryCount && Catches.ToldDay != Game.Day;
    }
}
