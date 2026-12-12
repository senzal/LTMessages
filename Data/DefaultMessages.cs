using System.Collections.Generic;

namespace LTMessages.Data
{
    /// <summary>The content written to a list file that does not exist yet.</summary>
    internal static class DefaultMessages
    {
        private static readonly string[] CommanderSet =
        {
            "# Pre-Movement & Positioning",
            "Stack,Stack on Tag",
            "Wait,Wait for the squad!",
            "Buffs,Buffs dropped near tag",
            "Stealth,Stack for stealth share",
            "Blast,Blast the field for might/stealth",
            "",
            "# Movement Commands",
            "Moving,Tag is moving",
            "Stop,Stop! Hold position",
            "Port,Port is on the marker",
            "Portal,Portal is up at marker",
            "Unlock-WP,Unlock the Waypoint!",
            "Take-WP,Take the Waypoint in chat",
            "Link-WP,Link the Waypoint in chat",
            "",
            "# Combat - Priority Actions",
            "Focus,Focus the target",
            "Kill-Adds,Kill the adds",
            "Spread,Spread out!",
            "Dodge,Dodge the AoE attacks!",
            "Rez,Rez downed players!",
            "Mount-CC,Springer or Warclaw up for CC",
            "Need-CC,We need CC!",
            "Safe,Area is clear - all safe",
            "",
            "# Objectives",
            "HP-Combat,Please let Tag start the combat HP!",
            "HP-Commune,Commune with HP and then stack on tag!",
            "F-Vista,F the Vista and then stack on tag!",
            "POI-Tag,Point of Interest on Tag!",
            "POI-Marker,Point of Interest on Marker",
            "",
            "# Squad Management",
            "Guard,We need 1-2 people to guard this spot",
            "Loot,F for loot! Some chests need manual looting",
            "Help,If you get lost ask for help!",
            "No-Drop,Please don't drop items. Let Commander set up stations.",
            "Break,We are taking a short break. BRB"
        };

        private static readonly string[] SampleSet = { "Stack,Stack on Tag" };

        public static IReadOnlyList<string> LinesFor(int listIndex) => listIndex == 0 ? CommanderSet : SampleSet;
    }
}
