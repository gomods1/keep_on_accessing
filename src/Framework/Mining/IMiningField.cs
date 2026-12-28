using System.Collections.Generic;
using UnityEngine;

namespace KomAccess.Mining
{
    /// <summary>One thing the hand can hit. Families decide its sound; the name is spoken.</summary>
    public struct Rock
    {
        public int Id;
        public Vector2 Pos;
        public RockFamily Family;
        public string Name;
        /// <summary>1 = untouched, near 0 = about to break.</summary>
        public float Health;
    }

    public enum RockFamily { Plain, Ore, FullOre, Treasure }

    /// <summary>The place where rocks are mined, as each game describes it. Read on the main thread only.</summary>
    public interface IMiningField
    {
        /// <summary>The hand mines now: the timer runs.</summary>
        bool Running { get; }
        /// <summary>A round is on, including the moments before and after the timer.</summary>
        bool Open { get; }
        float TimeLeft { get; }
        Camera Camera { get; }
        /// <summary>Radius of the circle that hits rocks, in world units.</summary>
        float Reach { get; }
        /// <summary>Every rock that can be hit now.</summary>
        void Collect(List<Rock> into);
        /// <summary>Ends the round early, as the game's own button on the screen does. False when it cannot be ended now.</summary>
        bool End();
        /// <summary>What this round has brought so far, for O.</summary>
        string Gathered();
    }
}
