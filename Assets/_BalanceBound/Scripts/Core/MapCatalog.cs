using System;
using UnityEngine;

namespace BalanceBound.Core
{
    public enum MapMechanic { CastleGust, VineSweep, IceSlick, LavaJets, Sandstorm, ElectricGrid, Updraft, TidalCurrent, CrystalQuake, SpiritSweep, PropellerBlast }

    public sealed class MapDefinition
    {
        public readonly string Key, Name, Hazards, Music, Warning, ActiveNotice;
        public readonly MapMechanic Mechanic;
        public readonly Color Accent;
        public readonly float Wind, DropRate, ProjectileMass;
        public MapDefinition(string key, string name, string hazards, string music, MapMechanic mechanic, Color accent,
            string warning, string active, float wind = 1, float drops = 1, float mass = 1)
        { Key = key; Name = name; Hazards = hazards; Music = music; Mechanic = mechanic; Accent = accent; Warning = warning; ActiveNotice = active; Wind = wind; DropRate = drops; ProjectileMass = mass; }
    }

    public static class MapCatalog
    {
        public const int Count = 11;
        public const int RandomChoice = Count;
        public const int ChoiceCount = Count + 1;
        private static readonly Sprite[] sprites = new Sprite[Count];
        public static readonly MapDefinition[] All = {
            new MapDefinition("Castle", "Moonlit Castle", "Castle gusts / falling stone", "Castle Tension", MapMechanic.CastleGust, new Color(0.7f,0.8f,1), "CASTLE GUST APPROACHING", "CASTLE GUST / HOLD YOUR GROUND"),
            new MapDefinition("ForestRuins", "Forest Ruins", "Low thorn sweeps / branches", "Canopy Dance", MapMechanic.VineSweep, new Color(0.45f,0.85f,0.3f), "THORN VINE APPROACHING / JUMP", "THORN SWEEP / STAY ABOVE THE VINE", 0.65f,1.15f,0.65f),
            new MapDefinition("SnowMountains", "Snow Mountains", "Slippery ice / falling icicles", "Frostbound Waltz", MapMechanic.IceSlick, new Color(0.65f,0.9f,1), "ICE FORMING / BRAKE EARLY", "ICY PLANK / LOW TRACTION", 1.1f,0.85f,0.8f),
            new MapDefinition("LavaVolcano", "Lava Volcano", "Erupting lava jets / cinders", "Molten Heart", MapMechanic.LavaJets, new Color(1,0.35f,0.08f), "LAVA VENTS GLOWING / MOVE AWAY", "LAVA JETS / KEEP CLEAR OF THE VENTS", 0.6f,0.85f,1.1f),
            new MapDefinition("DesertCanyon", "Desert Canyon", "Sandstorm gusts / rubble", "Dunes of Time", MapMechanic.Sandstorm, new Color(1,0.75f,0.3f), "SANDSTORM FRONT APPROACHING", "SANDSTORM / LEAN INTO THE WIND", 1.35f,1.25f,0.85f),
            new MapDefinition("NightCity", "Night City", "Electric zones / falling scrap", "Neon Circuit", MapMechanic.ElectricGrid, new Color(1,0.25f,0.85f), "POWER GRID CHARGING / JUMP", "ELECTRIC PLANK / JUMP THE LIVE ZONES", 0.8f,1,1.1f),
            new MapDefinition("SkyIslands", "Sky Islands", "Updraft columns / crosswinds", "Above the Clouds", MapMechanic.Updraft, new Color(0.7f,0.95f,1), "UPDRAFT FORMING / WATCH YOUR LANDING", "UPDRAFT / STEER YOUR LANDING", 1.3f,1.5f,0.5f),
            new MapDefinition("UnderwaterRuins", "Underwater Ruins", "Reversing currents / buoyancy", "Sunken Echoes", MapMechanic.TidalCurrent, new Color(0.2f,0.9f,0.9f), "TIDAL CURRENT ABOUT TO TURN", "TIDAL SURGE / STEER AGAINST THE CURRENT", 0.7f,1.4f,0.65f),
            new MapDefinition("CaveCrystals", "Cave Crystals", "Crystal quakes / falling shards", "Prism Resonance", MapMechanic.CrystalQuake, new Color(0.7f,0.4f,1), "CRYSTALS RESONATING / STAY CENTRAL", "CRYSTAL QUAKE / KEEP YOUR BALANCE", 0.35f,0.75f,1.15f),
            new MapDefinition("TempleShrine", "Temple Shrine", "Sweeping spirits / paper charms", "Lanterns at Dusk", MapMechanic.SpiritSweep, new Color(1,0.55f,0.75f), "SPIRIT WISP APPROACHING / JUMP", "SPIRIT SWEEP / STAY ABOVE THE WISP", 0.55f,1.4f,0.35f),
            new MapDefinition("AirshipPort", "Airship Port", "Propeller blasts / cargo crates", "Brass Horizon", MapMechanic.PropellerBlast, new Color(1,0.8f,0.4f), "PROPELLERS SPINNING UP / BRACE", "PROPELLER BLAST / TURBULENCE", 1.4f,1.05f,1.65f)
        };
        public static MapDefinition Active => All[SessionSettings.ActiveMap];
        public static int Resolve(int choice, int draw)
        {
            if (choice < 0 || choice >= ChoiceCount) throw new ArgumentOutOfRangeException(nameof(choice));
            return choice == RandomChoice ? ((draw % Count) + Count) % Count : choice;
        }
        public static Sprite Background(int map)
        {
            if (map < 0 || map >= Count) throw new ArgumentOutOfRangeException(nameof(map));
            if (sprites[map] == null) sprites[map] = map == 0 ? new MedievalArt()["NightArena"] : Resources.Load<Sprite>("Maps/" + All[map].Key);
            if (sprites[map] == null) throw new InvalidOperationException("Missing map background: " + All[map].Key + ". Prepare the map art in the Editor.");
            return sprites[map];
        }
        public static string SelectedName => SessionSettings.SelectedMap == RandomChoice ? "Random / surprise arena" : All[SessionSettings.SelectedMap].Name;
    }
}
