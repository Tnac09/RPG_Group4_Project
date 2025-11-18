/*
  Journey Through Emberwood — Text RPG (C# .NET 8)
  ----------------------------------------------------------------------------
  Movement input parsing by Tianac.
  All other systems (world, inventory, events, title screen, and text) by Ben.
*/

using System;
using System.Collections.Generic;
using System.Linq;

class Program
{

    // ROOM CLASS — by Ben
    sealed class Room
    {
        public int Id { get; }
        public string Description { get; }
        public Dictionary<string, int> Exits { get; }
        public Func<GameState, bool> OnEnter { get; set; }

        public Room(int id, string desc)
        {
            Id = id;
            Description = desc;
            Exits = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            OnEnter = _ => true;
        }
    }

    // GAME STATE — by Ben
    sealed class GameState
    {
        public int CurrentRoomId = 1;
        public bool Running = true;
        public bool Alive = true;
        public bool EndedPeacefully = false;

        public bool GateUnlocked = false;
        public bool KeyInAlley = true;
        public bool AmbushCleared = false;

        public List<string> Inventory { get; } = new List<string>();

        public void Reset()
        {
            CurrentRoomId = 1;
            Running = true;
            Alive = true;
            EndedPeacefully = false;
            GateUnlocked = false;
            KeyInAlley = true;
            AmbushCleared = false;
            Inventory.Clear();
            Inventory.Add("sack of gold");
        }

        public bool HasItem(string name) =>
            Inventory.Any(i => i.Equals(name, StringComparison.OrdinalIgnoreCase));

        public bool RemoveItem(string name)
        {
            var i = Inventory.FindIndex(s => s.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (i >= 0) { Inventory.RemoveAt(i); return true; }
            return false;
        }
    }

    static readonly Dictionary<int, Room> World = BuildWorld();

    // TITLE SCREEN — by Ben
    enum TitleChoice { None, Start, Help, Quit }

    static TitleChoice ShowTitle()
    {
        Console.Clear();
        Console.WriteLine("           /\\                    /\\                    /\\                    /\\                    /\\");
        Console.WriteLine("          /  \\        /\\        /  \\        /\\        /  \\        /\\        /  \\        /\\        /  \\");
        Console.WriteLine("     /\\  /    \\  /\\  /  \\  /\\  /    \\  /\\  /  \\  /\\  /    \\  /\\  /  \\  /\\  /    \\  /\\  /  \\  /\\  /    \\  /\\ ");
        Console.WriteLine("    /  \\/      \\/  \\/    \\/  \\/      \\/  \\/    \\/  \\/      \\/  \\/    \\/  \\/      \\/  \\/    \\/  \\/      \\/  \\/");
        Console.WriteLine("===============================================================================================================");
        Console.WriteLine("                              Journey Through Emberwood");
        Console.WriteLine("===============================================================================================================");
        Console.WriteLine("                          a game made by Tnac09 & Dothmar");
        Console.WriteLine("---------------------------------------------------------------------------------------------------------------");
        Console.WriteLine();
        Console.WriteLine("    [S] START GAME");
        Console.WriteLine("    [H] HELP");
        Console.WriteLine("    [Q] QUIT");
        Console.WriteLine();
        Console.WriteLine("---------------------------------------------------------------------------------------------------------------");
        Console.Write("> ");

        var c = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
        if (c == "S") return TitleChoice.Start;
        if (c == "H") return TitleChoice.Help;
        if (c == "Q") return TitleChoice.Quit;
        return TitleChoice.None;
    }

    // HELP SCREEN — by Ben
    static void ShowHelpScreen()
    {
        Console.Clear();
        Console.WriteLine("================================== HELP ==================================");
        Console.WriteLine("  MOVEMENT:  north   south   east   west");
        Console.WriteLine("  INVENTORY: inventory   (or)   inv");
        Console.WriteLine("  PICKUP:    pick up <item>");
        Console.WriteLine("  USE:       use <item>");
        Console.WriteLine("  BUY:       buy <item>");
        Console.WriteLine("=========================================================================== ");
        Console.Write("Press ENTER to return...");
        Console.ReadLine();
    }

    // MAIN LOOP — movement by Tianac
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        while (true)
        {
            var sel = ShowTitle();
            if (sel == TitleChoice.Quit) return;
            if (sel == TitleChoice.Help) { ShowHelpScreen(); continue; }
            if (sel == TitleChoice.Start) break;
        }

        var state = new GameState();
        state.Reset();
        PrintRoom(state);

        while (state.Running)
        {
            Console.Write("> ");
            var input = (Console.ReadLine() ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(input)) continue;

            var lower = input.ToLowerInvariant();

            // Movement system by Tianac
            if (lower == "north" || lower == "south" || lower == "east" || lower == "west")
            {
                AttemptMove(state, lower);
                continue;
            }
            else if (lower == "quit") break;

            // Commands by Ben
            if (lower == "look") { PrintRoom(state); continue; }
            if (lower == "inventory" || lower == "inv") { ShowInventory(state); continue; }
            if (lower.StartsWith("pick up ")) { HandlePickup(state, input.Substring(8).Trim()); continue; }
            if (lower.StartsWith("use ")) { HandleUseItem(state, input.Substring(4).Trim()); continue; }
            if (lower.StartsWith("buy ")) { HandleBuyItem(state, input.Substring(4).Trim()); continue; }

            // Short command help reminder
            Console.WriteLine("Unknown command.");
            Console.WriteLine("Try typing: north/south/east/west, inventory, pick up <item>, use <item>, buy <item>, look, quit.");
        }
    }

    // WORLD DATA — by Ben
    static Dictionary<int, Room> BuildWorld()
    {
        var r = new Dictionary<int, Room>();

        r[1] = new Room(1,
@"You enter a tavern, The Rusty Mug of Emberwood, is filled with smoke and the smell of ale. The barkeep regards you carefully as drunks call across the room.
Exits: NORTH — to the village square. SOUTH — to your room.");

        r[2] = new Room(2,
@"A modest chamber lit by a low burning candle. A straw filled bed offers rough comfort, and your pack sits on a creaking chair beside it.
Exits: NORTH — back to the tavern.");

        r[3] = new Room(3,
@"In the village square of Emberwood, merchants cry out prices as horses clop across the stones.
Exits: NORTH — to the bridge. EAST — to a narrow alley. SOUTH — to the tavern. WEST — to the blacksmith’s forge.");

        r[4] = new Room(4,
@"You face the roaring forge, its flames snarling as the blacksmith drives his hammer into hot steel with hardened, deliberate force.
Exits: EAST — to the square. WEST — to the forest trail. NORTH — to the storage shed.
A polished shortsword rests on the rack, catching the forge’s glow. With the right payment, it could easily find its way into your hands.");

        r[5] = new Room(5,
@"The alley is damp and silent. Trash piles against the walls, and rats scurry in the shadows.
Exits: WEST — to the square.
A rusted iron key lies half-buried in mud.");

        // Troll bridge — death
        r[6] = new Room(6,
@"You step north, leaving the square behind. At the ancient bridge, a monstrous troll prowls beneath the arch. Its claws find you…
YOU ARE DEAD.");
        r[6].OnEnter = s => { s.Alive = false; return false; };

        r[7] = new Room(7,
@"The path twists through Emberwood’s tall trees. A great iron gate blocks your way ahead.
Exits: EAST — to the blacksmith. WEST — to the gate (locked). SOUTH — back toward the village.");

        // Mimic — death
        r[8] = new Room(8,
@"You discover a ruined tower and a single chest inside. It trembles...
The lid snaps shut with teeth. YOU ARE DEAD.");
        r[8].OnEnter = s => { s.Alive = false; return false; };

        r[9] = new Room(9,
@"The great iron gate looms ahead, blocking your path. 
Exits: EAST — toward the forest trail. WEST — to the open clearing.");

        r[10] = new Room(10,
@"You stand in a moonlit clearing. Exits: EAST — to the gate. NORTH — along a winding trail.");

        // Goblin ambush — Ben
        r[11] = new Room(11,
@"As you ascend, the path narrows, clinging to the slopes of Emberwood’s peak..");

        r[11].OnEnter = s =>
        {
            if (s.AmbushCleared) return true;

            Console.WriteLine();
            Console.WriteLine("A goblin emerges from the thick brush, snarling and ready to strike!");
            if (s.HasItem("shortsword"))
            {
                Console.WriteLine("Your hand moves on instinct; you draw the shortsword.");
                Console.WriteLine("With a savage swing, your blade tears into the goblin. It screeches, staggers, and topples over.");
                Console.WriteLine("The goblin's jagged knife bounces across the cobblestones.");
                Console.WriteLine("Night drapes the land in silence once again. Northward lies an unobstructed path.");

                s.AmbushCleared = true;
                return true;
            }
            Console.WriteLine("You reach for a weapon, but your inventory is empty.");
            Console.WriteLine("Steel flashes as the goblin rams into you, claws and blade seeking flesh.");
            Console.WriteLine("Cold earth. Dimming stars. Silence.");
            Console.WriteLine("YOU ARE DEAD.");
            s.Alive = false;
            return false;
        };

        r[12] = new Room(12,
@"The rocky path climbs steeply. Exits: NORTH — to the hill summit. SOUTH — back to the narrow trail.");

        r[13] = new Room(13,
@"You reach the hilltop. Bright stars celebrate above. 
Emberwood’s journey has reached its glorious conclusion!");
        r[13].OnEnter = s => { s.EndedPeacefully = true; return false; };

        r[16] = new Room(16,
@"The shed looks barely standing, filled with decades of dust and tangled webs.
Exits: SOUTH — back to the forge. EAST — through a collapsed wall toward old ruins.");

        // Links
        r[1].Exits["north"] = 3; r[1].Exits["south"] = 2;
        r[2].Exits["north"] = 1;
        r[3].Exits["north"] = 6; r[3].Exits["east"] = 5; r[3].Exits["south"] = 1; r[3].Exits["west"] = 4;
        r[4].Exits["east"] = 3; r[4].Exits["west"] = 7; r[4].Exits["north"] = 16;
        r[5].Exits["west"] = 3;
        r[7].Exits["east"] = 4; r[7].Exits["west"] = 9; r[7].Exits["south"] = 3;
        r[9].Exits["east"] = 7; r[9].Exits["west"] = 10;
        r[10].Exits["east"] = 9; r[10].Exits["north"] = 11;
        r[11].Exits["south"] = 10; r[11].Exits["north"] = 12;
        r[12].Exits["south"] = 11; r[12].Exits["north"] = 13;
        r[16].Exits["south"] = 4; r[16].Exits["east"] = 8;

        return r;
    }

    // DISPLAY & MOVEMENT
    static void PrintRoom(GameState state)
    {
        var room = World[state.CurrentRoomId];
        Console.WriteLine();
        Console.WriteLine(room.Description);
        if (room.Id == 11 && state.AmbushCleared)
            Console.WriteLine("The goblin’s body sprawls lifeless in the brush, and beyond it, the northern path opens before you.");
    }

    static void AttemptMove(GameState state, string dir)
    {
        var cur = World[state.CurrentRoomId];
        if (cur.Id == 7 && dir == "west" && !state.GateUnlocked)
        {
            Console.WriteLine("The great iron gate is locked.");
            return;
        }
        if (!cur.Exits.TryGetValue(dir, out var nextId))
        {
            Console.WriteLine("That's not a direction you can go.");
            return;
        }
        state.CurrentRoomId = nextId;
        var next = World[state.CurrentRoomId];

        if (!next.OnEnter(state))
        {
            Console.WriteLine();
            Console.WriteLine(next.Description);
            if (!state.Alive || state.EndedPeacefully)
                PromptRestart(state);
            return;
        }
        PrintRoom(state);
    }

    // COMMANDS
    static void ShowInventory(GameState state)
    {
        if (state.Inventory.Count == 0) { Console.WriteLine("Inventory is empty."); return; }
        Console.WriteLine("Inventory:");
        foreach (var it in state.Inventory) Console.WriteLine("- " + it);
    }

    static void HandlePickup(GameState state, string itemRaw)
    {
        if (string.IsNullOrWhiteSpace(itemRaw)) { Console.WriteLine("Pick up what?"); return; }
        var item = itemRaw.ToLowerInvariant();
        if (state.CurrentRoomId == 5 && state.KeyInAlley && item.Contains("key"))
        {
            state.KeyInAlley = false;
            if (!state.HasItem("rusted iron key"))
            {
                state.Inventory.Add("rusted iron key");
                Console.WriteLine("You retrieve the key, rusted, iron, and steeped in Emberwood's forgotten past.");
            }
        }
        else
        {
            Console.WriteLine("There's nothing like that to pick up here.");
        }
    }

    static void HandleUseItem(GameState state, string item)
    {
        if (string.IsNullOrWhiteSpace(item)) { Console.WriteLine("Use what?"); return; }
        if (item.Contains("key")) HandleUseKey(state);
        else Console.WriteLine("You can't use that right now.");
    }

    static void HandleUseKey(GameState state)
    {
        if (!state.HasItem("rusted iron key"))
        {
            Console.WriteLine("You don't have the rusted iron key.");
            return;
        }
        if (state.CurrentRoomId != 7)
        {
            Console.WriteLine("You try the key, but there is no lock here that it fits.");
            return;
        }
        if (state.GateUnlocked)
        {
            Console.WriteLine("The gate is already unlocked.");
            return;
        }
        state.GateUnlocked = true;
        Console.WriteLine("The lock resists, then yields with a harsh clink. The gate to the west stands unlocked before you.");
    }

    static void HandleBuyItem(GameState state, string item)
    {
        if (string.IsNullOrWhiteSpace(item)) { Console.WriteLine("Buy what?"); return; }
        if (item.Contains("sword")) HandleBuySword(state);
        else Console.WriteLine("The blacksmith doesn't sell that.");
    }

    static void HandleBuySword(GameState state)
    {
        if (state.CurrentRoomId != 4)
        {
            Console.WriteLine("There's no smith here to sell you a sword.");
            return;
        }
        if (state.HasItem("shortsword"))
        {
            Console.WriteLine("You already have a shortsword.");
            return;
        }
        if (!state.HasItem("sack of gold"))
        {
            Console.WriteLine("You don't have anything to pay with.");
            return;
        }
        state.RemoveItem("sack of gold");
        state.Inventory.Add("shortsword");

        Console.WriteLine("You purchase a shortsword, handing over your sack of gold.");
    }

    // RESTART LOGIC
    static void PromptRestart(GameState state)
    {
        Console.WriteLine();
        Console.Write("Restart? (y/n): ");
        var ans = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

        if (ans == "y" || ans == "yes")
        {
            state.Reset();
            PrintRoom(state);
        }
        else
        {
            Console.WriteLine("If you're ready to stop, type 'quit', or restart your journey through Emberwood from the very beginning.");
            state.Reset();
            PrintRoom(state);
        }
    }
}