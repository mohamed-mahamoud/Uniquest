using System;

public static class GameSeed
{
    public static int DropSeed { get; private set; }

    public static void NewGame() => DropSeed = Guid.NewGuid().GetHashCode();

    public static void Load(int dropSeed) => DropSeed = dropSeed;

    public static Random DropRng(string id) => new Random(Hash(DropSeed, id));

    // FNV-1a: stable between sessions
    private static int Hash(int seed, string id)
    {
        unchecked
        {
            uint h = 2166136261;
            h = (h ^ (uint)seed) * 16777619;
            foreach (char c in id) h = (h ^ c) * 16777619;
            return (int)h;
        }
    }
}