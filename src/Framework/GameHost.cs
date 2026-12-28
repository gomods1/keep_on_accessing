using System;
using System.Collections.Generic;
using KomAccess.Mining;

namespace KomAccess
{
    /// <summary>
    /// What the framework has to know about a game. Each mod has exactly one, and it is the only thing the framework ever asks: the framework
    /// references no game assembly, so the same DLL runs in both games.
    /// </summary>
    public abstract class GameHost
    {
        public static GameHost Current;

        /// <summary>The game's name, as spoken.</summary>
        public abstract string Name { get; }
        /// <summary>Any type of the game's own assembly: used for the build check.</summary>
        public abstract Type GameType { get; }
        /// <summary>Size in bytes of the Assembly-CSharp.dll this mod was verified on.</summary>
        public abstract long KnownAssemblySize { get; }
        /// <summary>False until the game has loaded its save and language: nothing is spoken before that.</summary>
        public abstract bool Ready { get; }
        /// <summary>The game's language as a mod language code (en, fr, it, de, es, ja, ko, pl, pt-br, ru, zh-hans).</summary>
        public abstract string LangCode { get; }
        /// <summary>A transition covers the screen: what lies beneath is neither read nor pressed.</summary>
        public abstract bool Busy { get; }
        /// <summary>Registers the game's screens with the router, most specific first.</summary>
        public abstract void Register();
        /// <summary>The field where rocks are mined, or null while there is none.</summary>
        public abstract IMiningField Field { get; }
        /// <summary>Lines of the Status buffer: what the player owns, level, pickaxe.</summary>
        public virtual List<string> Status() => new List<string>();
        /// <summary>What the player owns, in one sentence (M).</summary>
        public virtual string Money() => null;
        /// <summary>The materials of this game, as they appear in object names and in the fields of its Tooltip class: "gold", "copper"... Spoken as mat_NAME.</summary>
        public abstract string[] Materials { get; }
        /// <summary>How much of a material the player can spend on upgrades.</summary>
        public abstract double Owned(string material);
        /// <summary>The price of the upgrade whose tooltip was filled last: the number the purchase itself compares with.</summary>
        public abstract double HoverPrice { get; }
        /// <summary>The game's Tooltip component type (each game has its own class of that name).</summary>
        public abstract Type TooltipType { get; }
        /// <summary>Every frame, after the language is known.</summary>
        public virtual void Tick() { }
        /// <summary>Test commands of this game (dev builds). True when the command was known.</summary>
        public virtual bool DevCommand(string[] a) => false;
        public virtual string DevState() => "";
    }
}
