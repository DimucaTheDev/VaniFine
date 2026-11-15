namespace VaniFine.Minecraft;

public readonly struct TropicalFishInfo(int value)
{
    public string PatternColor => ((value >> 24) & 0xFF) switch
    {
        0  => "white",
        1  => "orange",
        2  => "magenta",
        3  => "light_blue",
        4  => "yellow",
        5  => "lime",
        6  => "pink",
        7  => "gray",
        8  => "light_gray",
        9  => "cyan",
        10 => "purple",
        11 => "blue",
        12 => "brown",
        13 => "green",
        14 => "red",
        15 => "black",
        _  => "unknown"
    };

    public string BaseColor => ((value >> 16) & 0xFF) switch
    {
        0  => "white",
        1  => "orange",
        2  => "magenta",
        3  => "light_blue",
        4  => "yellow",
        5  => "lime",
        6  => "pink",
        7  => "gray",
        8  => "light_gray",
        9  => "cyan",
        10 => "purple",
        11 => "blue",
        12 => "brown",
        13 => "green",
        14 => "red",
        15 => "black",
        _  => "unknown"
    };

    public string Pattern => (((value >> 8) & 0xFF), value & 0xFF) switch
    {
        (0, 0) => "kob",
        (1, 0) => "sunstreak",
        (2, 0) => "snooper",
        (3, 0) => "dasher",
        (4, 0) => "brinely",
        (5, 0) => "spotty",

        (0, 1) => "flopper",
        (1, 1) => "stripey",
        (2, 1) => "glitter",
        (3, 1) => "blockfish",
        (4, 1) => "betty",
        (5, 1) => "clayfish",

        _ => "unknown"
    };
}